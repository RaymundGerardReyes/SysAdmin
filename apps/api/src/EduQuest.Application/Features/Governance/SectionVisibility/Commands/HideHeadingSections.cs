using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Governance.SectionVisibility;
using FluentValidation;

namespace EduQuest.Application.Features.Governance.SectionVisibility.Commands;

public sealed record HideSectionSelection(string SectionPath, string HeadingTitle);

public sealed record HideHeadingSectionsCommand(
    string DocumentKey,
    IReadOnlyList<HideSectionSelection> Selections,
    string AuditReason,
    string IdempotencyKey)
    : IControlledCommand<HideHeadingSectionsResultDto>
{
    public string CommandName => "Governance.HideHeadingSections";
    public string? TargetEntityType => "DocumentSectionVisibility";
    public string? TargetEntityId => DocumentKey;
}

public sealed record HideHeadingSectionsResultDto(
    string DocumentKey,
    IReadOnlyList<string> NormalizedRootHiddenPaths,
    IReadOnlyList<string> CascadedDescendantPaths);

public sealed class HideHeadingSectionsValidator : AbstractValidator<HideHeadingSectionsCommand>
{
    public HideHeadingSectionsValidator()
    {
        RuleFor(x => x.DocumentKey).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Selections).NotEmpty();
        RuleFor(x => x.AuditReason).NotEmpty().MinimumLength(5).MaximumLength(500);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class HideHeadingSectionsHandler(
    ISectionVisibilityRepository visibilityRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<HideHeadingSectionsCommand, HideHeadingSectionsResultDto>
{
    public async Task<Result<HideHeadingSectionsResultDto>> HandleAsync(
        HideHeadingSectionsCommand command,
        CancellationToken ct)
    {
        var docKey = command.DocumentKey.Trim().ToLowerInvariant();
        var titleByPath = new Dictionary<string, string>(StringComparer.Ordinal);
        var parsedPaths = new List<SectionHierarchyPath>(command.Selections.Count);

        foreach (var sel in command.Selections)
        {
            var path = SectionHierarchyPath.Create(sel.SectionPath);
            parsedPaths.Add(path);
            titleByPath[path.Value] = sel.HeadingTitle;
        }

        // Server-side authoritative collapse of redundant descendants (parity with multi-selection-normalizer.ts)
        var normalizedRoots = HeadingSectionHierarchyPolicy.NormalizeMultiSelection(parsedPaths);
        var existingSections = await visibilityRepository.GetByDocumentKeyAsync(docKey, ct);
        var existingByPath = existingSections.ToDictionary(s => s.SectionPath.Value, StringComparer.Ordinal);

        var utcNow = timeProvider.GetUtcNow();
        var toAdd = new List<DocumentSectionVisibility>();
        var cascaded = new List<string>();

        foreach (var root in normalizedRoots)
        {
            if (existingByPath.TryGetValue(root.Value, out var existing))
            {
                existing.Hide(command.AuditReason, actorContext.ActorId, utcNow);
            }
            else
            {
                var created = DocumentSectionVisibility.CreateHidden(
                    docKey,
                    root,
                    titleByPath.GetValueOrDefault(root.Value, root.Segments[^1]),
                    command.AuditReason,
                    actorContext.ActorId,
                    utcNow);
                toAdd.Add(created);
            }

            // Cascade hide to any tracked descendant headings under this root
            foreach (var existingDescendant in existingSections.Where(s => root.IsStrictAncestorOf(s.SectionPath)))
            {
                if (!existingDescendant.IsHidden)
                {
                    existingDescendant.Hide($"Cascade from parent '{root.Value}': {command.AuditReason}", actorContext.ActorId, utcNow);
                    cascaded.Add(existingDescendant.SectionPath.Value);
                }
            }
        }

        if (toAdd.Count > 0)
        {
            await visibilityRepository.AddRangeAsync(toAdd, ct);
        }

        return new HideHeadingSectionsResultDto(
            DocumentKey: docKey,
            NormalizedRootHiddenPaths: normalizedRoots.Select(p => p.Value).ToArray(),
            CascadedDescendantPaths: cascaded);
    }
}
