using EduQuest.Domain.Common;

namespace EduQuest.Domain.Access.Credentials;

/// <summary>
/// Non-secret domain event raised when an administrator issues a protected one-time credential release.
/// Must NEVER carry raw secret values or passwords.
/// </summary>
public sealed record CredentialReleaseIssuedDomainEvent(
    Guid CredentialReleaseId,
    Guid AccessAssignmentId,
    Guid ServiceAccountId,
    Guid RecipientEmployeeId,
    string IssuedByActorId,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset OccurredAtUtc)
    : DomainEventBase(OccurredAtUtc);
