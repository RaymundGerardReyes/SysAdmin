using EduQuest.Domain.Common;

namespace EduQuest.Domain.Access.Accounts;

/// <summary>
/// Raised when a ServiceAccount's non-secret vault pointer URI changes.
/// Stores pointer URIs only (never raw secret material).
/// </summary>
public sealed record ServiceAccountCredentialRefRotatedDomainEvent(
    Guid ServiceAccountId,
    Guid ServiceId,
    string AccountIdentifier,
    string? PreviousVaultRefUri,
    string? NewVaultRefUri,
    string RotatedByActorId,
    DateTimeOffset OccurredAtUtc)
    : DomainEventBase(OccurredAtUtc);
