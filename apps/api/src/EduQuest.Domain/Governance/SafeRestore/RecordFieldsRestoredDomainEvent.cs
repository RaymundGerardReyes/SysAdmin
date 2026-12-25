using EduQuest.Domain.Common;

namespace EduQuest.Domain.Governance.SafeRestore;

public sealed record RecordFieldsRestoredDomainEvent(
    string EntityType,
    string EntityId,
    Guid TargetVersionId,
    IReadOnlyCollection<string> RestoredFields,
    string AuditReason,
    string RestoredByActorId,
    DateTimeOffset OccurredAtUtc)
    : DomainEventBase(OccurredAtUtc);
