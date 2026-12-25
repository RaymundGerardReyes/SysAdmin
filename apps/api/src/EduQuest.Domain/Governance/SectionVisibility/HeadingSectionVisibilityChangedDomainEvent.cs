using EduQuest.Domain.Common;

namespace EduQuest.Domain.Governance.SectionVisibility;

public sealed record HeadingSectionVisibilityChangedDomainEvent(
    Guid SectionVisibilityId,
    string DocumentKey,
    string SectionPath,
    string HeadingTitle,
    bool IsHidden,
    string? Reason,
    string ActorId,
    DateTimeOffset OccurredAtUtc)
    : DomainEventBase(OccurredAtUtc);
