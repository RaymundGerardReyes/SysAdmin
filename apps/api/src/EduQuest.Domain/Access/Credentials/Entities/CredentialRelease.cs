using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.Users;

namespace EduQuest.Domain.Access.Credentials;

/// <summary>
/// Protected, expiring, single-use credential release tied to an active AccessAssignment.
/// Stores only a non-secret vault pointer snapshot — NEVER plaintext credentials.
/// Authorization relies on authenticated EduQuest session + LinkedEmployeeId == RecipientEmployeeId + ReleaseId.
/// </summary>
public sealed class CredentialRelease : AggregateRoot<Guid>
{
    private CredentialRelease(
        Guid id,
        Guid accessAssignmentId,
        Guid serviceAccountId,
        Guid recipientEmployeeId,
        CredentialVaultReference credentialVaultReferenceSnapshot,
        string? secretVersionReference,
        string issuedByActorId,
        DateTimeOffset expiresAtUtc,
        DateTimeOffset issuedAtUtc)
        : base(id)
    {
        AccessAssignmentId = accessAssignmentId;
        ServiceAccountId = serviceAccountId;
        RecipientEmployeeId = recipientEmployeeId;
        CredentialVaultReferenceSnapshot = credentialVaultReferenceSnapshot;
        SecretVersionReference = secretVersionReference;
        IssuedByActorId = issuedByActorId;
        ExpiresAtUtc = expiresAtUtc;

        RaiseDomainEvent(new CredentialReleaseIssuedDomainEvent(
            id,
            accessAssignmentId,
            serviceAccountId,
            recipientEmployeeId,
            issuedByActorId,
            expiresAtUtc,
            issuedAtUtc));
    }

    private CredentialRelease()
    {
        CredentialVaultReferenceSnapshot = default!;
        IssuedByActorId = string.Empty;
    }

    public Guid AccessAssignmentId { get; private set; }
    public Guid ServiceAccountId { get; private set; }
    public Guid RecipientEmployeeId { get; private set; }
    public CredentialVaultReference CredentialVaultReferenceSnapshot { get; private set; }
    public string? SecretVersionReference { get; private set; }
    public string IssuedByActorId { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset? ConsumedAtUtc { get; private set; }
    public string? ConsumedByActorId { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }
    public string? RevokedByActorId { get; private set; }
    public string? RevocationReason { get; private set; }

    public bool IsConsumed => ConsumedAtUtc.HasValue;
    public bool IsRevoked => RevokedAtUtc.HasValue;
    public bool IsExpired(DateTimeOffset utcNow) => utcNow >= ExpiresAtUtc;

    public string GetLifecycleStatus(DateTimeOffset utcNow)
    {
        if (IsConsumed) return "Consumed";
        if (IsRevoked) return "Revoked";
        if (IsExpired(utcNow)) return "Expired";
        return "Pending";
    }

    public static CredentialRelease Issue(
        Guid accessAssignmentId,
        Guid serviceAccountId,
        Guid recipientEmployeeId,
        CredentialVaultReference credentialVaultReferenceSnapshot,
        string? secretVersionReference,
        string issuedByActorId,
        DateTimeOffset expiresAtUtc,
        DateTimeOffset utcNow)
    {
        if (accessAssignmentId == Guid.Empty || serviceAccountId == Guid.Empty || recipientEmployeeId == Guid.Empty)
        {
            throw new DomainException(
                "CREDENTIAL_RELEASE_IDS_REQUIRED",
                "AccessAssignmentId, ServiceAccountId, and RecipientEmployeeId are required.");
        }

        ArgumentNullException.ThrowIfNull(credentialVaultReferenceSnapshot);

        if (string.IsNullOrWhiteSpace(issuedByActorId))
        {
            throw new DomainException("ACTOR_REQUIRED", "Issuing actor ID is required.");
        }

        if (expiresAtUtc <= utcNow)
        {
            throw new DomainException(
                "CREDENTIAL_RELEASE_EXPIRY_INVALID",
                "Credential release expiration must be in the future.");
        }

        var trimmedVersion = string.IsNullOrWhiteSpace(secretVersionReference)
            ? null
            : secretVersionReference.Trim();

        if (trimmedVersion is not null && trimmedVersion.Length > 128)
        {
            throw new DomainException(
                "SECRET_VERSION_REF_TOO_LONG",
                "Secret version reference cannot exceed 128 characters.");
        }

        return new CredentialRelease(
            Guid.CreateVersion7(),
            accessAssignmentId,
            serviceAccountId,
            recipientEmployeeId,
            credentialVaultReferenceSnapshot,
            trimmedVersion,
            issuedByActorId.Trim(),
            expiresAtUtc,
            utcNow);
    }

    public void EnsureRedeemable(Guid authenticatedEmployeeId, DateTimeOffset utcNow)
    {
        if (authenticatedEmployeeId == Guid.Empty || authenticatedEmployeeId != RecipientEmployeeId)
        {
            throw new DomainException(
                "CREDENTIAL_RELEASE_RECIPIENT_MISMATCH",
                "Only the assigned recipient employee can redeem this credential release.");
        }

        if (IsConsumed)
        {
            throw new DomainException(
                "CREDENTIAL_RELEASE_ALREADY_CONSUMED",
                "This one-time credential release has already been redeemed.");
        }

        if (IsRevoked)
        {
            throw new DomainException(
                "CREDENTIAL_RELEASE_REVOKED",
                "This credential release has been revoked.");
        }

        if (IsExpired(utcNow))
        {
            throw new DomainException(
                "CREDENTIAL_RELEASE_EXPIRED",
                "This credential release has expired. Request a new release from an administrator.");
        }
    }

    public void Consume(string actorId, DateTimeOffset utcNow)
    {
        if (string.IsNullOrWhiteSpace(actorId))
        {
            throw new DomainException("ACTOR_REQUIRED", "Redeeming actor ID is required.");
        }

        if (IsConsumed)
        {
            throw new DomainException("CREDENTIAL_RELEASE_ALREADY_CONSUMED", "Credential release has already been consumed.");
        }

        if (IsRevoked)
        {
            throw new DomainException("CREDENTIAL_RELEASE_REVOKED", "Revoked credential release cannot be consumed.");
        }

        if (IsExpired(utcNow))
        {
            throw new DomainException("CREDENTIAL_RELEASE_EXPIRED", "Expired credential release cannot be consumed.");
        }

        ConsumedAtUtc = utcNow;
        ConsumedByActorId = actorId.Trim();
    }

    public void Revoke(string reason, string actorId, DateTimeOffset utcNow)
    {
        if (IsConsumed || IsRevoked)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("CREDENTIAL_REVOCATION_REASON_REQUIRED", "A revocation reason is required.");
        }

        if (string.IsNullOrWhiteSpace(actorId))
        {
            throw new DomainException("ACTOR_REQUIRED", "Revoking actor ID is required.");
        }

        RevokedAtUtc = utcNow;
        RevokedByActorId = actorId.Trim();
        var trimmed = reason.Trim();
        RevocationReason = trimmed.Length <= 500 ? trimmed : trimmed[..500];
    }
}
