using EduQuest.Domain.Common;

namespace EduQuest.Domain.Access.Assignments;

public sealed record EmployeeAccessRemovedDomainEvent(
    Guid AccessAssignmentId,
    Guid ServiceId,
    Guid ServiceAccountId,
    Guid EmployeeId,
    string RemovalReason,
    string RemovedByActorId,
    DateTimeOffset OccurredAtUtc)
    : DomainEventBase(OccurredAtUtc);
