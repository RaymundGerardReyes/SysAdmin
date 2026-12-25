using EduQuest.Domain.Common;

namespace EduQuest.Domain.Reporting.Events;

public sealed record ReportingExportRequestedDomainEvent(
    Guid EventId,
    string ReportKey,
    string? TargetSpreadsheetId,
    string RequestedByActorId,
    DateTimeOffset OccurredAtUtc)
    : IDomainEvent;
