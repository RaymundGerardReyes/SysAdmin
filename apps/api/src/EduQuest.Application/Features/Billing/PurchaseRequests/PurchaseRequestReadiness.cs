using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Billing.PurchaseRequests;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Reporting.CrmDistribution;

namespace EduQuest.Application.Features.Billing.PurchaseRequests;

/// <summary>What still has to be filled in before a purchase request could be made, in plain words.</summary>
public static class PurchaseRequestReadiness
{
    public const string SupportedCurrency = "PHP";

    public static DateOnly TodayInManila(TimeProvider timeProvider) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(
            timeProvider.GetUtcNow(), CrmScheduleTimeCalculator.ResolveTimeZone("Asia/Manila")).DateTime);

    public static IReadOnlyList<string> FindMissing(
        SubscriptionDueSummaryDto subscription,
        PurchaseRequestProfile? profile,
        DateOnly today)
    {
        var missing = new List<string>();

        if (subscription.SubscriptionStatus != nameof(SubscriptionStatus.Active))
            missing.Add("The subscription is not active.");
        if (!HasVerifiedDueDate(subscription))
            missing.Add("Verify the next due date.");
        else if (subscription.VerifiedNextDueDate < today)
            missing.Add("The due date has passed. Set the next one.");
        if (subscription.ExpectedAmount <= 0m)
            missing.Add("Enter the expected amount.");
        if (subscription.CurrencyCode != SupportedCurrency)
            missing.Add($"Only {SupportedCurrency} is supported for now.");
        if (profile?.CategoryName is null)
            missing.Add("Enter the Zoho category.");
        if (profile?.SupplierName is null)
            missing.Add("Enter the supplier name.");

        return missing;
    }

    public static bool HasVerifiedDueDate(SubscriptionDueSummaryDto subscription) =>
        subscription.VerificationStatus == nameof(BillingVerificationStatus.Verified) &&
        subscription.VerifiedNextDueDate.HasValue;
}
