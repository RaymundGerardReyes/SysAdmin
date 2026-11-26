using EduQuest.Domain.Identity.Users;

namespace EduQuest.Domain.Identity.ExternalAuth;

public sealed record LoginEligibilityDecision(
    bool IsEligible,
    string? DenialCode = null,
    string? DenialMessage = null)
{
    public static LoginEligibilityDecision Eligible() => new(true);
    public static LoginEligibilityDecision Denied(string code, string message) => new(false, code, message);
}

/// <summary>
/// Pure domain policy reconciling ApplicationUserStatus + RegistryDesiredStatus + LinkedEmploymentStanding.
/// </summary>
public static class EffectiveLoginEligibilityPolicy
{
    public static LoginEligibilityDecision Evaluate(
        ApplicationUserStatus userStatus,
        RegistryDesiredStatus registryDesiredStatus,
        LinkedEmploymentStanding employmentStanding)
    {
        if (userStatus == ApplicationUserStatus.EmergencyDisabled)
        {
            return LoginEligibilityDecision.Denied(
                "USER_EMERGENCY_DISABLED",
                "This account has been emergency-disabled and cannot authenticate.");
        }

        if (userStatus == ApplicationUserStatus.Suspended)
        {
            return LoginEligibilityDecision.Denied(
                "USER_SUSPENDED",
                "This account is currently suspended.");
        }

        if (userStatus != ApplicationUserStatus.Active)
        {
            return LoginEligibilityDecision.Denied(
                "USER_NOT_ACTIVE",
                "This account is pending activation and cannot sign in yet.");
        }

        if (registryDesiredStatus != RegistryDesiredStatus.Enabled)
        {
            return LoginEligibilityDecision.Denied(
                "REGISTRY_LOGIN_DISABLED",
                "Login access is disabled by the authoritative Login Registry.");
        }

        if (employmentStanding == LinkedEmploymentStanding.Terminated)
        {
            return LoginEligibilityDecision.Denied(
                "EMPLOYMENT_TERMINATED",
                "Login access is blocked because linked employment status is terminated.");
        }

        return LoginEligibilityDecision.Eligible();
    }
}
