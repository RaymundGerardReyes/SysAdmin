using EduQuest.Domain.Common;
using EduQuest.Domain.Notifications.Rules;

namespace EduQuest.Domain.Notifications.Deliveries;

public sealed record NotificationDispatchedDomainEvent(
    Guid NotificationId,
    string DeduplicationKey,
    NotificationTriggerType TriggerType,
    NotificationSeverity Severity,
    string RecipientScope,
    string SubjectEntityType,
    string SubjectEntityId,
    DateTimeOffset OccurredAtUtc)
    : DomainEventBase(OccurredAtUtc);
