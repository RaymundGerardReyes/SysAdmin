using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Common;
using EduQuest.Domain.Notifications.Deliveries;
using EduQuest.Domain.Notifications.Rules;

namespace EduQuest.Application.Features.Notifications.Deliveries.Commands.EvaluateFutureDueNotifications;

public sealed class EvaluateFutureDueNotificationsHandler(
    ISubscriptionRepository subscriptionRepository,
    INotificationRepository notificationRepository,
    TimeProvider timeProvider)
    : IControlledCommandHandler<EvaluateFutureDueNotificationsCommand, FutureDueSweepResultDto>
{
    public async Task<Result<FutureDueSweepResultDto>> HandleAsync(
        EvaluateFutureDueNotificationsCommand command,
        CancellationToken ct)
    {
        var utcNow = timeProvider.GetUtcNow();
        var today = DateOnly.FromDateTime(utcNow.UtcDateTime);

        var dueSoonRules = await notificationRepository.GetEnabledRulesByTriggerAsync(
            NotificationTriggerType.SubscriptionDueSoon, ct);
        var overdueRules = await notificationRepository.GetEnabledRulesByTriggerAsync(
            NotificationTriggerType.SubscriptionOverdue, ct);

        var leadDays = dueSoonRules.FirstOrDefault(r => r.LeadDays.HasValue)?.LeadDays ?? 7;
        var dueSoonRecipient = dueSoonRules.FirstOrDefault()?.TargetRoleOrScope ?? "Finance";
        var overdueRecipient = overdueRules.FirstOrDefault()?.TargetRoleOrScope ?? "Admin";

        var subscriptions = await subscriptionRepository.ListAllAsync(SubscriptionStatus.Active, ct);
        var created = 0;
        var skipped = 0;

        foreach (var sub in subscriptions)
        {
            var calc = BillingDueStatusCalculator.Calculate(
                today,
                sub.VerifiedNextDueDate,
                sub.VerificationStatus,
                sub.Status,
                dueSoonThresholdDays: leadDays);

            if (calc is not (CalculatedDueStatus.DueSoon or CalculatedDueStatus.Overdue))
            {
                continue;
            }

            var isOverdue = calc == CalculatedDueStatus.Overdue;
            var trigger = isOverdue
                ? NotificationTriggerType.SubscriptionOverdue
                : NotificationTriggerType.SubscriptionDueSoon;
            var severity = isOverdue ? NotificationSeverity.Critical : NotificationSeverity.Warning;
            var recipient = isOverdue ? overdueRecipient : dueSoonRecipient;

            var dedupKey = NotificationDeduplicationPolicy.ForScheduledSweep(
                trigger,
                nameof(Subscription),
                sub.Id.ToString(),
                today);

            if (await notificationRepository.ExistsByDeduplicationKeyAsync(dedupKey, ct))
            {
                skipped++;
                continue;
            }

            var alert = Notification.Create(
                dedupKey,
                isOverdue ? "RULE-SUB-OVERDUE" : "RULE-SUB-DUE-SOON",
                trigger,
                severity,
                recipient,
                title: isOverdue
                    ? $"Subscription Overdue: {sub.BusinessId.Value} ({sub.PlanName})"
                    : $"Subscription Due Soon: {sub.BusinessId.Value} ({sub.PlanName})",
                message: $"Verified next due date {sub.VerifiedNextDueDate:yyyy-MM-dd} for {sub.PlanName} ({sub.ExpectedAmount:F2} {sub.CurrencyCode}) requires action.",
                subjectEntityType: nameof(Subscription),
                subjectEntityId: sub.Id.ToString(),
                actionRoute: $"/billing/subscriptions/{sub.Id}",
                utcNow: utcNow,
                emitDomainEvent: false);

            await notificationRepository.AddNotificationAsync(alert, ct);
            created++;
        }

        return new FutureDueSweepResultDto(today, subscriptions.Count, created, skipped);
    }
}
