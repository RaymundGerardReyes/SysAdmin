using EduQuest.Domain.Common;

namespace EduQuest.Domain.Billing.Subscriptions;

public sealed record BillingPeriod
{
    public DateOnly StartDate { get; init; }
    public DateOnly EndDate { get; init; }

    private BillingPeriod(DateOnly startDate, DateOnly endDate)
    {
        StartDate = startDate;
        EndDate = endDate;
    }

    private BillingPeriod()
    {
    }

    public static BillingPeriod Create(DateOnly startDate, DateOnly endDate)
    {
        if (endDate < startDate)
        {
            throw new DomainException(
                "BILLING_PERIOD_INVALID",
                "Billing period end date must be on or after the start date.");
        }

        return new BillingPeriod(startDate, endDate);
    }
}
