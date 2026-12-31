using EduQuest.Domain.Billing.Subscriptions;

namespace EduQuest.Domain.Billing.PurchaseRequests;

public static class RenewalSchedule
{
    /// <summary>Same subscription and due month always give the same reference, so a repeat can be recognised.</summary>
    public static string ReferenceFor(string subscriptionBusinessId, DateOnly dueDate) =>
        $"EQ-{subscriptionBusinessId}-{dueDate:yyyy-MM}";

    /// <summary>One request is allowed per key. A one-time charge has a single key however its date moves.</summary>
    public static string PeriodKeyFor(DateOnly dueDate, BillingCycle cycle) =>
        cycle == BillingCycle.OneTime ? "once" : $"{dueDate:yyyy-MM}";

    /// <summary>A date this close to the previous bill is more likely a correction than a new bill.</summary>
    public static bool IsTooCloseToPrevious(DateOnly dueDate, DateOnly? previousDueDate, BillingCycle cycle)
    {
        var months = CycleMonths(cycle);
        if (previousDueDate is not { } previous || months == 0) return false;
        var fullCycle = previous.AddMonths(months).DayNumber - previous.DayNumber;
        return Math.Abs(dueDate.DayNumber - previous.DayNumber) * 2 < fullCycle;
    }

    /// <summary>The period a renewal is expected to cover, or null for a one-time charge.</summary>
    public static BillingPeriod? ExpectedPeriod(DateOnly dueDate, BillingCycle cycle)
    {
        var months = CycleMonths(cycle);
        return months == 0 ? null : BillingPeriod.Create(dueDate, dueDate.AddMonths(months).AddDays(-1));
    }

    private static int CycleMonths(BillingCycle cycle) => cycle switch
    {
        BillingCycle.Monthly => 1,
        BillingCycle.Quarterly => 3,
        BillingCycle.Annual => 12,
        _ => 0
    };
}
