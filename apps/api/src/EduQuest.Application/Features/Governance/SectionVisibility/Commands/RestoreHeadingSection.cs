using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Governance.SectionVisibility;
using FluentValidation;

namespace EduQuest.Application.Features.Governance.SectionVisibility.Commands;

public sealed record RestoreHeadingSectionCommand(
    string DocumentKey,
    string SectionPath,
    string AuditReason,
    string IdempotencyKey)
    : IControlledCommand<RestoreHeadingSectionResultDto>
{
    public string CommandName => "Governance.RestoreHeadingSection";
    public string? TargetEntityType => "DocumentSectionVisibility";
    public string? TargetEntityId => $"{DocumentKey}:{SectionPath}";
}

public sealed record RestoreHeadingSectionResultDto(
    string DocumentKey,
    string SectionPath,
    DateTimeOffset RestoredAtUtc);

public sealed class RestoreHeadingSectionValidator : AbstractValidator<RestoreHeadingSectionCommand>
{
    public RestoreHeadingSectionValidator()
    {
        RuleFor(x => x.DocumentKey).NotEmpty().MaximumLength(128);
        RuleFor(x => x.SectionPath).NotEmpty().MaximumLength(256);
        RuleFor(x => x.AuditReason).NotEmpty().MinimumLength(5).MaximumLength(500);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class RestoreHeadingSectionHandler(
    ISectionVisibilityRepository visibilityRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<RestoreHeadingSectionCommand, RestoreHeadingSectionResultDto>
{
    public async Task<Result<RestoreHeadingSectionResultDto>> HandleAsync(
        RestoreHeadingSectionCommand command,
        CancellationToken ct)
    {
        var docKey = command.DocumentKey.Trim().ToLowerInvariant();
        var targetPath = SectionHierarchyPath.Create(command.SectionPath);

        var sections = await visibilityRepository.GetByDocumentKeyAsync(docKey, ct);
        var target = sections.FirstOrDefault(s => s.SectionPath == targetPath);

        if (target is null)
        {
            return Error.NotFound("SECTION_VISIBILITY_NOT_FOUND", $"Section '{targetPath.Value}' was not found.");
        }

        var currentlyHiddenPaths = sections
            .Where(s => s.IsHidden)
            .Select(s => s.SectionPath.Value)
            .ToHashSet(StringComparer.Ordinal);

        var utcNow = timeProvider.GetUtcNow();

        // Enforces ParentHierarchyValidOnRestoreRule (throws DomainException -> 422 if any ancestor is hidden)
        target.Restore(currentlyHiddenPaths, actorContext.ActorId, utcNow);

        return new RestoreHeadingSectionResultDto(docKey, targetPath.Value, utcNow);
    }
}
