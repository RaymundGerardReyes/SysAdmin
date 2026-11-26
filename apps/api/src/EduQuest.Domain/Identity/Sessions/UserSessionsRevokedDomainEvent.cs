using EduQuest.Domain.Common;

namespace EduQuest.Domain.Identity.Sessions;

public sealed record UserSessionsRevokedDomainEvent(
    Guid UserId,
    string UserBusinessId,
    int RevokedSessionCount,
    string Reason,
    string RevokedByActorId,
    DateTimeOffset OccurredAtUtc)
    : DomainEventBase(OccurredAtUtc);
