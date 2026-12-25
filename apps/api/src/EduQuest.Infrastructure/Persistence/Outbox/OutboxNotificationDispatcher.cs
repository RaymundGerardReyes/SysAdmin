using EduQuest.Domain.Notifications.Deliveries;
using EduQuest.Domain.Notifications.Rules;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Outbox;

internal static class OutboxNotificationDispatcher
{
    public static async Task DispatchAsync(
        EduQuestDbContext dbContext,
        NotificationTriggerType trigger,
        string defaultRuleCode,
        NotificationSeverity defaultSeverity,
        string defaultScope,
        string subjectEntityType,
        string subjectEntityId,
        Guid eventId,
        string title,
        string message,
        string actionRoute,
        DateTimeOffset occurredAtUtc,
        CancellationToken ct)
    {
        var configured = await dbContext.NotificationRules.AsNoTracking()
            .Where(r => r.TriggerType == trigger)
            .OrderBy(r => r.Code)
            .ToListAsync(ct);

        var targets = configured.Count == 0
            ? [(Code: defaultRuleCode, Severity: defaultSeverity, Scope: defaultScope, SuffixRule: false)]
            : configured
                .Where(r => r.IsEnabled)
                .Select(r => (r.Code, r.Severity, Scope: r.TargetRoleOrScope, SuffixRule: configured.Count > 1))
                .ToArray();

        if (targets.Length == 0) return;

        var added = 0;
        foreach (var target in targets)
        {
            var dedupSubject = target.SuffixRule ? $"{subjectEntityId}:{target.Code}" : subjectEntityId;
            var dedup = NotificationDeduplicationPolicy.ForDomainEvent(trigger, subjectEntityType, dedupSubject, eventId);
            if (await dbContext.Notifications.AsNoTracking().AnyAsync(n => n.DeduplicationKey == dedup, ct))
                continue;

            dbContext.Notifications.Add(Notification.Create(
                dedup, target.Code, trigger, target.Severity, target.Scope,
                title, message, subjectEntityType, subjectEntityId, actionRoute, occurredAtUtc));
            added++;
        }

        if (added > 0) await dbContext.SaveChangesAsync(ct);
    }
}
