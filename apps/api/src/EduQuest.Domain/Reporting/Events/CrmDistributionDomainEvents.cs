using EduQuest.Domain.Common;

namespace EduQuest.Domain.Reporting.Events;

public sealed record CrmReportDispatchRequestedDomainEvent(
    Guid EventId,
    Guid DeliveryId,
    Guid? ScheduleId,
    Guid OwnerApplicationUserId,
    DateTimeOffset OccurredAtUtc)
    : IDomainEvent;

public sealed record CrmScheduleDueDomainEvent(
    Guid EventId,
    Guid ScheduleId,
    Guid OwnerApplicationUserId,
    DateTimeOffset ScheduledForUtc,
    DateTimeOffset OccurredAtUtc)
    : IDomainEvent;
