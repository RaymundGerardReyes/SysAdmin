using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.ExternalAuth;
using EduQuest.Domain.Identity.Sessions;

namespace EduQuest.Domain.Identity.Users;

public sealed partial class ApplicationUser : AggregateRoot<Guid>
{
    private readonly List<ApplicationSession> _sessions = [];
    private readonly List<Guid> _roleIds = [];

    private ApplicationUser(
        Guid id,
        UserBusinessId businessId,
        string normalizedEmail,
        string displayName,
        Guid? linkedEmployeeId,
        CredentialVaultReference? credentialVaultRef)
        : base(id)
    {
        BusinessId = businessId;
        NormalizedEmail = normalizedEmail;
        DisplayName = displayName;
        LinkedEmployeeId = linkedEmployeeId;
        CredentialVaultRef = credentialVaultRef;
        Status = ApplicationUserStatus.Active;
        RegistryDesiredStatus = RegistryDesiredStatus.Enabled;
        EmploymentStanding = linkedEmployeeId.HasValue
            ? LinkedEmploymentStanding.Active
            : LinkedEmploymentStanding.NotLinked;
    }

    // Reserved for EF Core materialization
    private ApplicationUser()
    {
        BusinessId = default!;
        NormalizedEmail = string.Empty;
        DisplayName = string.Empty;
    }

    public UserBusinessId BusinessId { get; private set; }
    public string NormalizedEmail { get; private set; }
    public string DisplayName { get; private set; }
    public Guid? LinkedEmployeeId { get; private set; }
    public ApplicationUserStatus Status { get; private set; }
    public RegistryDesiredStatus RegistryDesiredStatus { get; private set; }
    public LinkedEmploymentStanding EmploymentStanding { get; private set; }
    public CredentialVaultReference? CredentialVaultRef { get; private set; }
    public ExternalIdentity? GoogleIdentity { get; private set; }

    public IReadOnlyCollection<ApplicationSession> Sessions => _sessions.AsReadOnly();
    public IReadOnlyCollection<Guid> RoleIds => _roleIds.AsReadOnly();

    public static ApplicationUser Create(
        UserBusinessId businessId,
        string email,
        string displayName,
        Guid? linkedEmployeeId = null,
        CredentialVaultReference? credentialVaultRef = null)
    {
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@', StringComparison.Ordinal))
        {
            throw new DomainException("USER_EMAIL_INVALID", "A valid corporate email address is required.");
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new DomainException("USER_DISPLAY_NAME_REQUIRED", "Display name is required.");
        }

        return new ApplicationUser(
            Guid.CreateVersion7(),
            businessId,
            email.Trim().ToLowerInvariant(),
            displayName.Trim(),
            linkedEmployeeId,
            credentialVaultRef);
    }

    /// <summary>
    /// First-login Google OIDC binding. Enforces ImmutableGoogleSubjectBindingRule so an existing
    /// Google 'sub' can never be silently overwritten by a login attempt.
    /// </summary>
    public ExternalIdentity BindFirstLoginGoogleSubject(
        GoogleSubjectId subjectId,
        string verifiedEmail,
        DateTimeOffset utcNow)
    {
        CheckRule(new ImmutableGoogleSubjectBindingRule(GoogleIdentity?.SubjectId, subjectId));

        if (GoogleIdentity is not null)
        {
            // Idempotent same-subject login: refresh verification timestamp only.
            GoogleIdentity.RecordLogin(verifiedEmail, utcNow);
            return GoogleIdentity;
        }

        GoogleIdentity = ExternalIdentity.CreateGoogleBinding(Id, subjectId, verifiedEmail, utcNow);
        return GoogleIdentity;
    }

    /// <summary>
    /// High-privilege administrative rebind. Requires an explicit audit reason and immediately revokes all active sessions.
    /// </summary>
    public void RebindGoogleSubject(
        GoogleSubjectId newSubjectId,
        string verifiedEmail,
        string auditReason,
        string actorId,
        DateTimeOffset utcNow)
    {
        if (string.IsNullOrWhiteSpace(auditReason))
        {
            throw new DomainException(
                "REBIND_REASON_REQUIRED",
                "An explicit audit reason is required to rebind a user's Google identity.");
        }

        if (GoogleIdentity is null)
        {
            GoogleIdentity = ExternalIdentity.CreateGoogleBinding(Id, newSubjectId, verifiedEmail, utcNow);
        }
        else
        {
            GoogleIdentity.PrivilegedRebind(newSubjectId, verifiedEmail, utcNow);
        }

        RevokeAllSessions(auditReason, actorId, utcNow);
    }
}
