using EduQuest.Domain.Common;

namespace EduQuest.Domain.Governance.SafeRestore;

public sealed class RestoreReasonRequiredRule(string? reason) : IBusinessRule
{
    public string Code => "SAFE_RESTORE_REASON_REQUIRED";

    public string Message =>
        "A descriptive business reason (at least 10 characters) is mandatory for all SafeRestore operations.";

    public bool IsBroken() => string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 10;
}
