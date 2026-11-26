using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Access.Accounts;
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
            try
            {
                await RunScheduledSweepAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unhandled exception during FutureDueNotificationSchedulerWorker sweep.");
            }
        }
    }

    public async Task<int> RunScheduledSweepAsync(CancellationToken ct = default)
    {
        using var scope = scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
        var notificationRepository = scope.ServiceProvider.GetRequiredService<INotificationRepository>();

        var utcNow = timeProvider.GetUtcNow();
        var today = DateOnly.FromDateTime(utcNow.UtcDateTime);
        var created = 0;

        var subscriptions = await dbContext.Subscriptions.AsNoTracking()
            .Where(s => s.Status == SubscriptionStatus.Active)
            .ToListAsync(ct);

        foreach (var sub in subscriptions)
        {
            var calc = BillingDueStatusCalculator.Calculate(today, sub.VerifiedNextDueDate, sub.VerificationStatus, sub.Status);
            if (calc is not (CalculatedDueStatus.DueSoon or CalculatedDueStatus.Overdue)) continue;

            var isOverdue = calc == CalculatedDueStatus.Overdue;
            var trigger = isOverdue ? NotificationTriggerType.SubscriptionOverdue : NotificationTriggerType.SubscriptionDueSoon;
            var dedup = NotificationDeduplicationPolicy.ForScheduledSweep(trigger, nameof(Subscription), sub.Id.ToString(), today);

            if (await notificationRepository.ExistsByDeduplicationKeyAsync(dedup, ct)) continue;

            await notificationRepository.AddNotificationAsync(
                Notification.Create(
                    dedup,
                    isOverdue ? "RULE-SUB-OVERDUE" : "RULE-SUB-DUE-SOON",
                    trigger,
                    isOverdue ? NotificationSeverity.Critical : NotificationSeverity.Warning,
                    "*",
                    isOverdue ? $"Subscription Overdue: {sub.BusinessId.Value}" : $"Subscription Due Soon: {sub.BusinessId.Value}",
                    $"{sub.PlanName} due on {sub.VerifiedNextDueDate:yyyy-MM-dd} ({sub.ExpectedAmount:F2} {sub.CurrencyCode}).",
                    nameof(Subscription),
                    sub.Id.ToString(),
                    $"/billing/subscriptions/{sub.Id}",
                    utcNow),
                ct);
            created++;
        }

        var unverifiedAccounts = await dbContext.ServiceAccounts.AsNoTracking()
            .Where(a => a.VerificationStatus == ProviderVerificationStatus.Unverified)
            .ToListAsync(ct);

        foreach (var acc in unverifiedAccounts)
        {
            var dedup = NotificationDeduplicationPolicy.ForScheduledSweep(
                NotificationTriggerType.ServiceAccountUnverified, nameof(ServiceAccount), acc.Id.ToString(), today);
            if (await notificationRepository.ExistsByDeduplicationKeyAsync(dedup, ct)) continue;

            await notificationRepository.AddNotificationAsync(
                Notification.Create(
                    dedup,
                    "RULE-ACC-UNVERIFIED",
                    NotificationTriggerType.ServiceAccountUnverified,
                    NotificationSeverity.Warning,
                    "*",
                    $"Unverified Service Account: {acc.DisplayLabel}",
                    $"Service account '{acc.AccountIdentifier.Value}' requires provider verification.",
                    nameof(ServiceAccount),
                    acc.Id.ToString(),
                    $"/access/services/{acc.ServiceId}/accounts",
                    utcNow),
                ct);
            created++;
        }

        if (created > 0)
        {
            await dbContext.SaveChangesAsync(ct);
        }

        return created;
    }
}
