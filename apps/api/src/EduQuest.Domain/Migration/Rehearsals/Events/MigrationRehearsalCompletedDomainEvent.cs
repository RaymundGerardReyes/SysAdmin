using EduQuest.Domain.Common;

namespace EduQuest.Domain.Migration.Rehearsals;

public sealed record MigrationRehearsalCompletedDomainEvent(
    Guid MigrationRunId,
    string ManifestHash,
    ReconciliationStatus Status,
    int SourceRowCount,
    int StagedValidCount,
    int QuarantinedExceptionCount,
    DateTimeOffset OccurredAtUtc)
    : DomainEventBase(OccurredAtUtc);
