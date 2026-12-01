using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.ExternalAuth;
using EduQuest.Domain.Identity.Sessions;

namespace EduQuest.Domain.Identity.Users;

public sealed class ApplicationUser : AggregateRoot<Guid>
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

    public ApplicationSession IssueSession(
        string? clientIpAddress,
        string? userAgent,
        TimeSpan lifetime,
        DateTimeOffset utcNow)
    {
        var eligibility = EffectiveLoginEligibilityPolicy.Evaluate(
            Status,
            RegistryDesiredStatus,
            EmploymentStanding);

        if (!eligibility.IsEligible)
        {
            throw new DomainException(eligibility.DenialCode!, eligibility.DenialMessage!);
        }

        var session = ApplicationSession.Create(Id, clientIpAddress, userAgent, utcNow, utcNow.Add(lifetime));
        _sessions.Add(session);
        return session;
    }

    public int RevokeAllSessions(string reason, string actorId, DateTimeOffset utcNow)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("REVOCATION_REASON_REQUIRED", "A revocation reason is required.");
        }

        var revokedCount = 0;
        foreach (var session in _sessions.Where(s => s.IsActiveAt(utcNow)))
        {
            session.Revoke(reason, actorId, utcNow);
            revokedCount++;
        }

        RaiseDomainEvent(new UserSessionsRevokedDomainEvent(
            UserId: Id,
            UserBusinessId: BusinessId.Value,
            RevokedSessionCount: revokedCount,
            Reason: reason.Trim(),
            RevokedByActorId: actorId,
            OccurredAtUtc: utcNow));

        return revokedCount;
    }

    public int EmergencyDisable(string reason, string actorId, DateTimeOffset utcNow)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("EMERGENCY_DISABLE_REASON_REQUIRED", "An emergency disable reason is required.");
        }

        Status = ApplicationUserStatus.EmergencyDisabled;
        return RevokeAllSessions($"EMERGENCY_DISABLE: {reason.Trim()}", actorId, utcNow);
    }

    public void UpdateProfile(
        string displayName,
        Guid? linkedEmployeeId,
        LinkedEmploymentStanding resolvedStanding,
        CredentialVaultReference? credentialVaultRef)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new DomainException("USER_DISPLAY_NAME_REQUIRED", "Display name is required.");
        }

        if (!linkedEmployeeId.HasValue && resolvedStanding != LinkedEmploymentStanding.NotLinked)
        {
            throw new DomainException(
                "USER_STANDING_MISMATCH",
                "An application user without a linked employee must have NotLinked employment standing.");
        }

        if (linkedEmployeeId.HasValue && resolvedStanding == LinkedEmploymentStanding.NotLinked)
        {
            throw new DomainException(
                "USER_STANDING_MISMATCH",
                "A linked application user cannot have NotLinked employment standing.");
        }

        DisplayName = displayName.Trim();
        LinkedEmployeeId = linkedEmployeeId;
        EmploymentStanding = resolvedStanding;
        CredentialVaultRef = credentialVaultRef;
    }

    public void Reactivate(string reason, string actorId, DateTimeOffset utcNow)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("USER_REACTIVATION_REASON_REQUIRED", "A reactivation reason is required.");
        }

        if (EmploymentStanding == LinkedEmploymentStanding.Terminated)
        {
            throw new DomainException(
                "USER_TERMINATED_CANNOT_REACTIVATE",
                "Cannot reactivate an application user whose linked employment standing is Terminated.");
        }

        if (Status == ApplicationUserStatus.Active)
        {
            return;
        }

        Status = ApplicationUserStatus.Active;
    }

    public bool RevokeSession(Guid sessionId, string reason, string actorId, DateTimeOffset utcNow)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("REVOCATION_REASON_REQUIRED", "A revocation reason is required.");
        }

        var session = _sessions.FirstOrDefault(s => s.Id == sessionId);
        if (session is null || !session.IsActiveAt(utcNow))
        {
            return false;
        }

        session.Revoke(reason.Trim(), actorId, utcNow);
        return true;
    }

    public void UpdateRegistryDesiredStatus(RegistryDesiredStatus desiredStatus) =>
        RegistryDesiredStatus = desiredStatus;

    public void UpdateEmploymentStanding(LinkedEmploymentStanding standing) =>
        EmploymentStanding = standing;

    public void RestoreDisplayName(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new DomainException("USER_DISPLAY_NAME_REQUIRED", "Display name cannot be empty.");
        }

        DisplayName = displayName.Trim();
    }
}
