using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Features.Billing.PurchaseRequests;
using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Billing.PurchaseRequests;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Notifications.Deliveries;
using EduQuest.Domain.Notifications.Rules;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EduQuest.Infrastructure.BackgroundWorkers;

public sealed class FutureDueNotificationSchedulerWorker(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<FutureDueNotificationSchedulerWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(15));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try { await RunScheduledSweepAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Unhandled exception during FutureDueNotificationSchedulerWorker sweep."); }
        }
    }

    public async Task<int> RunScheduledSweepAsync(CancellationToken ct = default)
    {
        using var scope = scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
        var notificationRepository = scope.ServiceProvider.GetRequiredService<INotificationRepository>();

        var utcNow = timeProvider.GetUtcNow();
        var today = PurchaseRequestReadiness.TodayInManila(timeProvider);
        var created = 0;

        var rulesByTrigger = (await dbContext.NotificationRules.AsNoTracking()
            .Where(r => r.TriggerType == NotificationTriggerType.SubscriptionDueSoon
                || r.TriggerType == NotificationTriggerType.SubscriptionOverdue
                || r.TriggerType == NotificationTriggerType.ServiceAccountUnverified)
            .OrderBy(r => r.Code)
            .ToListAsync(ct))
            .GroupBy(r => r.TriggerType)
            .ToDictionary(g => g.Key, g => g.ToList());

        var dueSoonTargets = ResolveTargets(rulesByTrigger, NotificationTriggerType.SubscriptionDueSoon, "RULE-SUB-DUE-SOON", NotificationSeverity.Warning, "*", 7);
        var overdueTargets = ResolveTargets(rulesByTrigger, NotificationTriggerType.SubscriptionOverdue, "RULE-SUB-OVERDUE", NotificationSeverity.Critical, "*", 0);
        var unverifiedTargets = ResolveTargets(rulesByTrigger, NotificationTriggerType.ServiceAccountUnverified, "RULE-ACC-UNVERIFIED", NotificationSeverity.Warning, "*", 0);

        if (dueSoonTargets.Length > 0 || overdueTargets.Length > 0)
        {
            var subscriptions = await dbContext.Subscriptions.AsNoTracking()
                .Where(s => s.Status == SubscriptionStatus.Active)
                .ToListAsync(ct);
            var ownReminderDays = await dbContext.PurchaseRequestProfiles.AsNoTracking()
                .Where(p => p.ReminderDays != null)
                .ToDictionaryAsync(p => p.SubscriptionId, p => p.ReminderDays, ct);

            foreach (var sub in subscriptions)
            {
                foreach (var target in dueSoonTargets)
                {
                    var calc = BillingDueStatusCalculator.Calculate(today, sub.VerifiedNextDueDate, sub.VerificationStatus, sub.Status, dueSoonThresholdDays: PaymentTimingPolicy.ReminderDays(ownReminderDays.GetValueOrDefault(sub.Id), target.LeadDays));
                    if (calc != CalculatedDueStatus.DueSoon) continue;
                    created += await TryAddScheduledAsync(
                        notificationRepository, NotificationTriggerType.SubscriptionDueSoon, target, nameof(Subscription),
                        sub.Id.ToString(), today, $"Subscription Due Soon: {sub.BusinessId.Value}",
                        $"{sub.PlanName} due on {sub.VerifiedNextDueDate:yyyy-MM-dd} ({sub.ExpectedAmount:F2} {sub.CurrencyCode}).",
                        $"/billing/subscriptions/{sub.Id}", utcNow, ct);
                }

                foreach (var target in overdueTargets)
                {
                    var calc = BillingDueStatusCalculator.Calculate(today, sub.VerifiedNextDueDate, sub.VerificationStatus, sub.Status);
                    if (calc != CalculatedDueStatus.Overdue) continue;
                    created += await TryAddScheduledAsync(
                        notificationRepository, NotificationTriggerType.SubscriptionOverdue, target, nameof(Subscription),
                        sub.Id.ToString(), today, $"Subscription Overdue: {sub.BusinessId.Value}",
                        $"{sub.PlanName} due on {sub.VerifiedNextDueDate:yyyy-MM-dd} ({sub.ExpectedAmount:F2} {sub.CurrencyCode}).",
                        $"/billing/subscriptions/{sub.Id}", utcNow, ct);
                }
            }
        }

        if (unverifiedTargets.Length > 0)
        {
            var unverifiedAccounts = await dbContext.ServiceAccounts.AsNoTracking()
                .Where(a => a.VerificationStatus == ProviderVerificationStatus.Unverified)
                .ToListAsync(ct);

            foreach (var acc in unverifiedAccounts)
            {
                foreach (var target in unverifiedTargets)
                {
                    created += await TryAddScheduledAsync(
                        notificationRepository, NotificationTriggerType.ServiceAccountUnverified, target, nameof(ServiceAccount),
                        acc.Id.ToString(), today, $"Unverified Service Account: {acc.DisplayLabel}",
                        $"Service account '{acc.AccountIdentifier.Value}' requires provider verification.",
                        $"/access/services/{acc.ServiceId}/accounts", utcNow, ct);
                }
            }
        }

        if (created > 0) await dbContext.SaveChangesAsync(ct);
        return created;
    }

    private sealed record ScheduledRuleTarget(string Code, NotificationSeverity Severity, string Scope, int LeadDays, bool SuffixRule);

    private static ScheduledRuleTarget[] ResolveTargets(
        Dictionary<NotificationTriggerType, List<NotificationRule>> rulesByTrigger,
        NotificationTriggerType trigger,
        string defaultCode,
        NotificationSeverity defaultSeverity,
        string defaultScope,
        int defaultLeadDays)
    {
        if (!rulesByTrigger.TryGetValue(trigger, out var rules) || rules.Count == 0)
            return [new ScheduledRuleTarget(defaultCode, defaultSeverity, defaultScope, defaultLeadDays, false)];

        return rules
            .Where(r => r.IsEnabled)
            .Select(r => new ScheduledRuleTarget(r.Code, r.Severity, r.TargetRoleOrScope, r.LeadDays ?? defaultLeadDays, rules.Count > 1))
            .ToArray();
    }

    private static async Task<int> TryAddScheduledAsync(
        INotificationRepository repo,
        NotificationTriggerType trigger,
        ScheduledRuleTarget target,
        string subjectType,
        string subjectId,
        DateOnly today,
        string title,
        string message,
        string actionRoute,
        DateTimeOffset utcNow,
        CancellationToken ct)
    {
        var dedupSubject = target.SuffixRule ? $"{subjectId}:{target.Code}" : subjectId;
        var dedup = NotificationDeduplicationPolicy.ForScheduledSweep(trigger, subjectType, dedupSubject, today);
        if (await repo.ExistsByDeduplicationKeyAsync(dedup, ct)) return 0;

        await repo.AddNotificationAsync(
            Notification.Create(dedup, target.Code, trigger, target.Severity, target.Scope, title, message, subjectType, subjectId, actionRoute, utcNow),
            ct);
        return 1;
    }
}
