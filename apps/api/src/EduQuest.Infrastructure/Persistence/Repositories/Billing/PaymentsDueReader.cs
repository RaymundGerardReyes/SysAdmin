using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Billing.PurchaseRequests;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Notifications.Rules;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Billing;

public sealed class PaymentsDueReader(EduQuestDbContext dbContext) : IPaymentsDueReader
{
    public async Task<PaymentsDueSource> ReadAsync(CancellationToken ct)
    {
        var rows = await (
            from sub in dbContext.Subscriptions.AsNoTracking()
            join svc in dbContext.Services.AsNoTracking() on sub.ServiceId equals svc.Id
            where sub.Status == SubscriptionStatus.Active
                && sub.VerificationStatus == BillingVerificationStatus.Verified
                && sub.VerifiedNextDueDate != null
            select new { Subscription = sub, ServiceName = svc.Name })
            .ToListAsync(ct);
        if (rows.Count == 0) return new PaymentsDueSource([], null);

        var ids = rows.Select(r => r.Subscription.Id).ToArray();
        var earliestDue = rows.Min(r => r.Subscription.VerifiedNextDueDate!.Value);

        var profiles = await dbContext.PurchaseRequestProfiles.AsNoTracking()
            .Where(p => ids.Contains(p.SubscriptionId))
            .ToDictionaryAsync(p => p.SubscriptionId, ct);
        var requests = (await dbContext.PurchaseRequests.AsNoTracking()
            .Where(r => ids.Contains(r.SubscriptionId) && r.Status != PurchaseRequestStatus.Cancelled)
            .ToListAsync(ct)).ToLookup(r => r.SubscriptionId);

        // A void keeps the period of the payment it reverses, so both are always loaded together.
        var ledger = (await dbContext.Payments.AsNoTracking()
            .Where(p => ids.Contains(p.SubscriptionId) && p.CoveredPeriod.EndDate >= earliestDue)
            .Select(p => new
            {
                p.SubscriptionId,
                Entry = new LedgerCoverage(
                    p.Id, p.CoveredPeriod.StartDate, p.CoveredPeriod.EndDate, p.EntryStatus, p.VoidedPaymentId)
            })
            .ToListAsync(ct)).ToLookup(x => x.SubscriptionId, x => x.Entry);

        var bills = rows.Select(row =>
        {
            var sub = row.Subscription;
            var dueDate = sub.VerifiedNextDueDate!.Value;
            var key = RenewalSchedule.PeriodKeyFor(dueDate, sub.Cycle);
            var mine = requests[sub.Id].ToArray();
            return new BillSnapshot(
                sub,
                row.ServiceName,
                profiles.GetValueOrDefault(sub.Id),
                PaymentCoverage.IsPaid(dueDate, ledger[sub.Id].ToArray()),
                mine.FirstOrDefault(r => r.PeriodKey == key),
                mine.Where(r => r.PeriodKey != key).Max(r => (DateOnly?)r.DueDate));
        }).ToArray();

        return new PaymentsDueSource(bills, await ReadRuleDaysAsync(ct));
    }

    /// <summary>Switching a rule off stops its alerts but keeps its days, so the bill is still shown.</summary>
    private async Task<int?> ReadRuleDaysAsync(CancellationToken ct)
    {
        var rules = await dbContext.NotificationRules.AsNoTracking()
            .Where(r => r.TriggerType == NotificationTriggerType.SubscriptionDueSoon && r.LeadDays != null)
            .Select(r => new { r.IsEnabled, r.LeadDays })
            .ToListAsync(ct);
        var enabled = rules.Where(r => r.IsEnabled).ToArray();
        return (enabled.Length > 0 ? enabled : [.. rules]).Max(r => r.LeadDays);
    }
}
