using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.Users;

namespace EduQuest.Domain.Access.Accounts;

public sealed class ServiceAccount : AggregateRoot<Guid>
{
    private ServiceAccount(
        Guid id,
        Guid serviceId,
        AccountIdentifier accountIdentifier,
        string displayLabel,
        bool isSharedAccount,
        CredentialVaultReference? credentialVaultRef,
        ExternalAccountStatus externalStatus,
        ProviderVerificationStatus verificationStatus)
        : base(id)
    {
        ServiceId = serviceId;
        AccountIdentifier = accountIdentifier;
        DisplayLabel = displayLabel;
        IsSharedAccount = isSharedAccount;
        CredentialVaultRef = credentialVaultRef;
        ExternalStatus = externalStatus;
        VerificationStatus = verificationStatus;
    }

    private ServiceAccount()
    {
        AccountIdentifier = default!;
        DisplayLabel = string.Empty;
    }

    public Guid ServiceId { get; private set; }
    public AccountIdentifier AccountIdentifier { get; private set; }
    public string DisplayLabel { get; private set; }
    public bool IsSharedAccount { get; private set; }
    public CredentialVaultReference? CredentialVaultRef { get; private set; }

    /// <summary>False for SSO accounts and for older text-only references, which never held a password.</summary>
    public bool HasStoredPassword => CredentialVaultRef?.IsStoredPassword ?? false;

    public ExternalAccountStatus ExternalStatus { get; private set; }
    public ProviderVerificationStatus VerificationStatus { get; private set; }
    public DateTimeOffset? VerifiedAtUtc { get; private set; }
    public string? VerifiedByActorId { get; private set; }
    public string? VerificationNotes { get; private set; }
    public string? StatusChangeReason { get; private set; }

    public static ServiceAccount Create(
        Guid serviceId,
        AccountIdentifier accountIdentifier,
        string displayLabel,
        bool isSharedAccount,
        CredentialVaultReference? credentialVaultRef = null,
        ExternalAccountStatus initialStatus = ExternalAccountStatus.PendingVerification)
    {
        if (serviceId == Guid.Empty)
        {
            throw new DomainException("SERVICE_ID_REQUIRED", "ServiceAccount must reference an existing Service.");
        }

        if (string.IsNullOrWhiteSpace(displayLabel))
        {
            throw new DomainException("ACCOUNT_LABEL_REQUIRED", "ServiceAccount display label is required.");
        }

        return new ServiceAccount(
            Guid.CreateVersion7(),
            serviceId,
            accountIdentifier,
            displayLabel.Trim(),
            isSharedAccount,
            credentialVaultRef,
            initialStatus,
            ProviderVerificationStatus.Unverified);
    }

    public void RecordProviderVerification(
        ProviderVerificationStatus status,
        string verifiedByActorId,
        string? notes,
        DateTimeOffset utcNow)
    {
        if (string.IsNullOrWhiteSpace(verifiedByActorId))
        {
            throw new DomainException("VERIFIER_ACTOR_REQUIRED", "Verifier actor ID is required.");
        }

        VerificationStatus = status;
        VerifiedByActorId = verifiedByActorId.Trim();
        VerifiedAtUtc = utcNow;
        VerificationNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

        if (status == ProviderVerificationStatus.Verified && ExternalStatus == ExternalAccountStatus.PendingVerification)
        {
            ExternalStatus = ExternalAccountStatus.Active;
        }
    }

    public void UpdateExternalStatus(
        ExternalAccountStatus newStatus,
        int activeAssignmentCount,
        string? auditOrOverrideReason)
    {
        var policy = SharedAccountProtectionPolicy.EvaluateStatusChange(
            IsSharedAccount,
            activeAssignmentCount,
            newStatus,
            auditOrOverrideReason);

        if (!policy.IsAllowed)
        {
            throw new DomainException(policy.DenialCode!, policy.DenialMessage!);
        }

        ExternalStatus = newStatus;
        StatusChangeReason = string.IsNullOrWhiteSpace(auditOrOverrideReason) ? null : auditOrOverrideReason.Trim();
    }

    public void UpdateDetails(string displayLabel, CredentialVaultReference? credentialVaultRef)
    {
        if (string.IsNullOrWhiteSpace(displayLabel))
        {
            throw new DomainException("ACCOUNT_LABEL_REQUIRED", "ServiceAccount display label is required.");
        }

        DisplayLabel = displayLabel.Trim();
        CredentialVaultRef = credentialVaultRef;
    }

    public void RestoreDetails(
        string displayLabel,
        bool isSharedAccount,
        CredentialVaultReference? credentialVaultRef)
    {
        if (string.IsNullOrWhiteSpace(displayLabel))
        {
            throw new DomainException("ACCOUNT_LABEL_REQUIRED", "ServiceAccount display label is required.");
        }

        DisplayLabel = displayLabel.Trim();
        IsSharedAccount = isSharedAccount;
        CredentialVaultRef = credentialVaultRef;
    }

    public void RecordCredentialVaultRotation(
        string? previousVaultRefUri,
        string rotatedByActorId,
        DateTimeOffset utcNow)
    {
        RaiseDomainEvent(new ServiceAccountCredentialRefRotatedDomainEvent(
            Id,
            ServiceId,
            AccountIdentifier.Value,
            previousVaultRefUri,
            CredentialVaultRef?.ReferenceUri,
            string.IsNullOrWhiteSpace(rotatedByActorId) ? "system" : rotatedByActorId.Trim(),
            utcNow));
    }
}
