using EduQuest.Domain.Notifications.Rules;

namespace EduQuest.Domain.Notifications.Deliveries;

public static class NotificationDeduplicationPolicy
{
    public static DeduplicationKey ForDomainEvent(
        NotificationTriggerType triggerType,
        string entityType,
        string entityId,
        Guid sourceEventId) =>
        DeduplicationKey.Create($"evt:{triggerType}:{entityType}:{entityId}:{sourceEventId:N}");

    public static DeduplicationKey ForScheduledSweep(
        NotificationTriggerType triggerType,
        string entityType,
        string entityId,
        DateOnly windowDate) =>
        DeduplicationKey.Create($"sweep:{triggerType}:{entityType}:{entityId}:{windowDate:yyyy-MM-dd}");
}
