using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Features.Billing.PurchaseRequests;
using EduQuest.Domain.Billing.PurchaseRequests;
using Microsoft.Extensions.DependencyInjection;

namespace EduQuest.Infrastructure.ZohoExpense;

/// <summary>Finds bills whose chosen day has come and records one request for each.</summary>
public sealed class PurchaseRequestPlanner(IServiceScopeFactory scopeFactory, PurchaseRequestStore store)
{
    public async Task<int> PlanDueAsync(DateOnly today, CancellationToken ct)
    {
        PaymentsDueSource source;
        await using (var scope = scopeFactory.CreateAsyncScope())
        {
            source = await scope.ServiceProvider.GetRequiredService<IPaymentsDueReader>().ReadAsync(ct);
        }

        var planned = 0;
        foreach (var bill in source.Bills.Where(b => ShouldPlan(b, source.RuleReminderDays, today)))
        {
            if (await store.PlanAsync(bill, CopyOf(bill), HoldReason(bill), ct)) planned++;
        }

        return planned;
    }

    public static bool ShouldPlan(BillSnapshot bill, int? ruleDays, DateOnly today)
    {
        if (bill.IsPaid || bill.Request is not null ||
            bill.Profile is not { CreateAutomatically: true, CategoryName: not null, SupplierName: not null } profile)
        {
            return false;
        }

        var dueDate = bill.Subscription.VerifiedNextDueDate!.Value;
        var days = PaymentTimingPolicy.RequestDays(
            profile.RequestDays, PaymentTimingPolicy.ReminderDays(profile.ReminderDays, ruleDays));
        return dueDate >= today &&
            PaymentTimingPolicy.HasStarted(today, dueDate, days) &&
            bill.Subscription.ExpectedAmount > 0m &&
            bill.Subscription.CurrencyCode == PurchaseRequestReadiness.SupportedCurrency;
    }

    private static string? HoldReason(BillSnapshot bill) =>
        RenewalSchedule.IsTooCloseToPrevious(
            bill.Subscription.VerifiedNextDueDate!.Value, bill.PreviousRequestDueDate, bill.Subscription.Cycle)
            ? $"This due date is very close to the last request, due {bill.PreviousRequestDueDate:yyyy-MM-dd}. Check it before sending."
            : null;

    private static PurchaseRequestBill CopyOf(BillSnapshot bill) => new(
        bill.ServiceName,
        bill.Subscription.PlanName,
        bill.Subscription.Cycle,
        bill.Subscription.ExpectedAmount,
        bill.Subscription.CurrencyCode,
        bill.Profile!.CategoryName!,
        bill.Profile.SupplierName!,
        bill.Profile.SupplierAddress,
        bill.Profile.VatStatus);
}
