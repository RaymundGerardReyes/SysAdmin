using EduQuest.Domain.Common;

namespace EduQuest.Domain.Billing.Subscriptions;

public sealed class UnverifiedDueDateCannotBeMarkedPaidRule(
    BillingVerificationStatus verificationStatus,
    DateOnly? verifiedNextDueDate) : IBusinessRule
{
    public string Code => "SUBSCRIPTION_DUE_DATE_UNVERIFIED";

    public string Message =>
        "A payment cannot be recorded against a subscription whose next due date has not been verified.";

    public bool IsBroken() =>
        verificationStatus != BillingVerificationStatus.Verified || !verifiedNextDueDate.HasValue;
}
