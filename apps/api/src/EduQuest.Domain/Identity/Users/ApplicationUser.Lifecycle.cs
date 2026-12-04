using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.ExternalAuth;
using EduQuest.Domain.Identity.Sessions;

namespace EduQuest.Domain.Identity.Users;

public sealed partial class ApplicationUser
{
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

    public int Suspend(string reason, string actorId, DateTimeOffset utcNow)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("USER_SUSPENSION_REASON_REQUIRED", "A suspension reason is required.");
        }

        if (Status == ApplicationUserStatus.EmergencyDisabled)
        {
            throw new DomainException(
                "USER_EMERGENCY_DISABLED",
                "Cannot suspend an emergency-disabled user; reactivate explicitly if authorized.");
        }

        Status = ApplicationUserStatus.Suspended;
        return RevokeAllSessions($"SUSPENDED: {reason.Trim()}", actorId, utcNow);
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
