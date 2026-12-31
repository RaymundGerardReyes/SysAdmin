using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Billing.PurchaseRequests;
using EduQuest.Domain.Billing.Subscriptions;

namespace EduQuest.Application.Features.Billing.PaymentsDue;

public static class PaymentsDueBuilder
{
    public static PaymentsDueDto Build(PaymentsDueSource source, DateOnly today)
    {
        // A paid one-time charge has no next date to set, so there is nothing left to do.
        var items = source.Bills
            .Where(bill => !(bill.IsPaid && bill.Subscription.Cycle == BillingCycle.OneTime))
            .Where(bill => PaymentTimingPolicy.HasStarted(
                today,
                bill.Subscription.VerifiedNextDueDate!.Value,
                PaymentTimingPolicy.ReminderDays(bill.Profile?.ReminderDays, source.RuleReminderDays)))
            .Select(bill => ToItem(bill, today))
            .OrderBy(item => item.IsPaid)
            .ThenBy(item => item.DaysUntilDue)
            .ThenByDescending(item => item.Amount)
            .ThenBy(item => item.BusinessId, StringComparer.Ordinal)
            .ToArray();

        var totals = items
            .Where(item => !item.IsPaid)
            .GroupBy(item => item.CurrencyCode, StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .Select(group => new PaymentsDueTotalDto(group.Key, group.Sum(item => item.Amount)))
            .ToArray();

        return new PaymentsDueDto(today, items, totals);
    }

    private static PaymentDueItemDto ToItem(BillSnapshot bill, DateOnly today)
    {
        var subscription = bill.Subscription;
        var dueDate = subscription.VerifiedNextDueDate!.Value;
        return new PaymentDueItemDto(
            subscription.Id,
            subscription.BusinessId.Value,
            bill.ServiceName,
            subscription.PlanName,
            subscription.ExpectedAmount,
            subscription.CurrencyCode,
            dueDate,
            PaymentTimingPolicy.DaysUntilDue(today, dueDate),
            bill.IsPaid,
            NextAction(bill),
            bill.Request?.Status.ToString(),
            bill.Request?.StatusReason);
    }

    private static string NextAction(BillSnapshot bill)
    {
        if (bill.IsPaid) return "SetNextDueDate";
        if (bill.Request?.CanRetry == true) return "ReviewRequest";
        return bill.Profile is { CreateAutomatically: true } profile &&
            (profile.CategoryName is null || profile.SupplierName is null)
            ? "CompleteDetails"
            : "RecordPayment";
    }
}
