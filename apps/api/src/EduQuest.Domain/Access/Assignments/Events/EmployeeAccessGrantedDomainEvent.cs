using EduQuest.Domain.Common;

namespace EduQuest.Domain.Access.Assignments;

public sealed record EmployeeAccessGrantedDomainEvent(
    Guid AccessAssignmentId,
    Guid ServiceId,
    Guid ServiceAccountId,
    Guid EmployeeId,
    string AccessRole,
    string GrantedByActorId,
    DateTimeOffset OccurredAtUtc)
    : DomainEventBase(OccurredAtUtc);
