namespace EduQuest.Domain.Billing.Subscriptions;

public static class BillingDueStatusCalculator
{
    public static CalculatedDueStatus Calculate(
        DateOnly today,
        DateOnly? verifiedNextDueDate,
        BillingVerificationStatus verificationStatus,
        SubscriptionStatus subscriptionStatus,
        int dueSoonThresholdDays = 7,
        int upcomingThresholdDays = 30)
    {
        if (subscriptionStatus != SubscriptionStatus.Active)
        {
            return CalculatedDueStatus.Inactive;
        }

        if (verificationStatus != BillingVerificationStatus.Verified || !verifiedNextDueDate.HasValue)
        {
            return CalculatedDueStatus.Unverified;
        }

        var dueDate = verifiedNextDueDate.Value;
        if (dueDate < today)
        {
            return CalculatedDueStatus.Overdue;
        }

        if (dueDate <= today.AddDays(dueSoonThresholdDays))
        {
            return CalculatedDueStatus.DueSoon;
        }

        if (dueDate <= today.AddDays(upcomingThresholdDays))
        {
            return CalculatedDueStatus.Upcoming;
        }

        return CalculatedDueStatus.Current;
    }
}
