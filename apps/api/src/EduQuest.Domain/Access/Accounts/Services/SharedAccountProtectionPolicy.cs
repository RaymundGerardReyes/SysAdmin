namespace EduQuest.Domain.Access.Accounts;

public sealed record SharedAccountProtectionResult(bool IsAllowed, string? DenialCode, string? DenialMessage);

public static class SharedAccountProtectionPolicy
{
    public static SharedAccountProtectionResult EvaluateStatusChange(
        bool isSharedAccount,
        int activeAssignmentCount,
        ExternalAccountStatus targetStatus,
        string? overrideReason)
    {
        var isDestructiveTransition = targetStatus is ExternalAccountStatus.Suspended or ExternalAccountStatus.Deactivated;
        var hasSharedImpact = (isSharedAccount && activeAssignmentCount > 0) || activeAssignmentCount > 1;

        if (isDestructiveTransition && hasSharedImpact && string.IsNullOrWhiteSpace(overrideReason))
        {
            return new SharedAccountProtectionResult(
                IsAllowed: false,
                DenialCode: "SHARED_ACCOUNT_PROTECTION_BLOCKED",
                DenialMessage:
                    $"Cannot transition shared ServiceAccount with {activeAssignmentCount} active employee assignment(s) to '{targetStatus}' without an explicit audit override reason.");
        }

        return new SharedAccountProtectionResult(true, null, null);
    }
}
