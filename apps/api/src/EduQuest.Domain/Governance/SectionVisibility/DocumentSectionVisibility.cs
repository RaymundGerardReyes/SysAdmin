using EduQuest.Domain.Common;

namespace EduQuest.Domain.Governance.SectionVisibility;

public sealed class DocumentSectionVisibility : AggregateRoot<Guid>
{
    private DocumentSectionVisibility(
        Guid id,
        string documentKey,
        SectionHierarchyPath sectionPath,
        string headingTitle)
        : base(id)
    {
        DocumentKey = documentKey;
        SectionPath = sectionPath;
        HeadingTitle = headingTitle;
        IsHidden = false;
    }

    private DocumentSectionVisibility()
    {
        DocumentKey = string.Empty;
        SectionPath = default!;
        HeadingTitle = string.Empty;
    }

    public string DocumentKey { get; private set; }
    public SectionHierarchyPath SectionPath { get; private set; }
    public string HeadingTitle { get; private set; }
    public bool IsHidden { get; private set; }
    public string? HiddenReason { get; private set; }
    public string? HiddenByActorId { get; private set; }
    public DateTimeOffset? HiddenAtUtc { get; private set; }
    public string? LastRestoredByActorId { get; private set; }
    public DateTimeOffset? LastRestoredAtUtc { get; private set; }

    public static DocumentSectionVisibility CreateHidden(
        string documentKey,
        SectionHierarchyPath sectionPath,
        string headingTitle,
        string reason,
        string actorId,
        DateTimeOffset utcNow)
    {
        if (string.IsNullOrWhiteSpace(documentKey))
        {
            throw new DomainException("DOCUMENT_KEY_REQUIRED", "Document key is required.");
        }

        var entity = new DocumentSectionVisibility(
            Guid.CreateVersion7(),
            documentKey.Trim().ToLowerInvariant(),
            sectionPath,
            string.IsNullOrWhiteSpace(headingTitle) ? sectionPath.Segments[^1] : headingTitle.Trim());

        entity.Hide(reason, actorId, utcNow);
        return entity;
    }

    public void Hide(string reason, string actorId, DateTimeOffset utcNow)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("HIDE_SECTION_REASON_REQUIRED", "A reason is required to hide a heading section.");
        }

        IsHidden = true;
        HiddenReason = reason.Trim();
        HiddenByActorId = actorId;
        HiddenAtUtc = utcNow;

        RaiseDomainEvent(new HeadingSectionVisibilityChangedDomainEvent(
            Id,
            DocumentKey,
            SectionPath.Value,
            HeadingTitle,
            IsHidden: true,
            HiddenReason,
            actorId,
            utcNow));
    }

    public void Restore(
        IReadOnlySet<string> currentlyHiddenPathsInDocument,
        string actorId,
        DateTimeOffset utcNow)
    {
        CheckRule(new ParentHierarchyValidOnRestoreRule(SectionPath, currentlyHiddenPathsInDocument));

        IsHidden = false;
        HiddenReason = null;
        LastRestoredByActorId = actorId;
        LastRestoredAtUtc = utcNow;

        RaiseDomainEvent(new HeadingSectionVisibilityChangedDomainEvent(
            Id,
            DocumentKey,
            SectionPath.Value,
            HeadingTitle,
            IsHidden: false,
            Reason: null,
            actorId,
            utcNow));
    }
}
