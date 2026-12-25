using EduQuest.Domain.Common;
using EduQuest.Domain.Notifications.Rules;

namespace EduQuest.Domain.Notifications.Deliveries;

public sealed class Notification : AggregateRoot<Guid>
{
    private readonly List<NotificationDelivery> _deliveries = [];

    private Notification(
        Guid id,
        DeduplicationKey deduplicationKey,
        string? ruleCode,
        NotificationTriggerType triggerType,
        NotificationSeverity severity,
        string recipientScope,
        string title,
        string message,
        string subjectEntityType,
        string subjectEntityId,
        string actionRoute,
        DateTimeOffset occurredAtUtc)
        : base(id)
    {
        DeduplicationKey = deduplicationKey;
        RuleCode = ruleCode;
        TriggerType = triggerType;
        Severity = severity;
        RecipientScope = recipientScope;
        Title = title;
        Message = message;
        SubjectEntityType = subjectEntityType;
        SubjectEntityId = subjectEntityId;
        ActionRoute = actionRoute;
        OccurredAtUtc = occurredAtUtc;
    }

    private Notification()
    {
        DeduplicationKey = default!;
        RecipientScope = "*";
        Title = string.Empty;
        Message = string.Empty;
        SubjectEntityType = string.Empty;
        SubjectEntityId = string.Empty;
        ActionRoute = "/overview";
    }

    public DeduplicationKey DeduplicationKey { get; private set; }
    public string? RuleCode { get; private set; }
    public NotificationTriggerType TriggerType { get; private set; }
    public NotificationSeverity Severity { get; private set; }
    public string RecipientScope { get; private set; }
    public string Title { get; private set; }
    public string Message { get; private set; }
    public string SubjectEntityType { get; private set; }
    public string SubjectEntityId { get; private set; }
    public string ActionRoute { get; private set; }
    public bool IsRead { get; private set; }
    public DateTimeOffset? ReadAtUtc { get; private set; }
    public string? ReadByActorId { get; private set; }
    public bool IsDismissed { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }

    public IReadOnlyCollection<NotificationDelivery> Deliveries => _deliveries.AsReadOnly();

    public static Notification Create(
        DeduplicationKey deduplicationKey,
        string? ruleCode,
        NotificationTriggerType triggerType,
        NotificationSeverity severity,
        string recipientScope,
        string title,
        string message,
        string subjectEntityType,
        string subjectEntityId,
        string actionRoute,
        DateTimeOffset utcNow,
        bool emitDomainEvent = false)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainException("NOTIFICATION_TITLE_REQUIRED", "Notification title is required.");
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            throw new DomainException("NOTIFICATION_MESSAGE_REQUIRED", "Notification message is required.");
        }

        var notification = new Notification(
            Guid.CreateVersion7(),
            deduplicationKey,
            string.IsNullOrWhiteSpace(ruleCode) ? null : ruleCode.Trim().ToUpperInvariant(),
            triggerType,
            severity,
            string.IsNullOrWhiteSpace(recipientScope) ? "*" : recipientScope.Trim(),
            title.Trim(),
            message.Trim(),
            subjectEntityType.Trim(),
            subjectEntityId.Trim(),
            string.IsNullOrWhiteSpace(actionRoute) ? "/overview" : actionRoute.Trim(),
            utcNow);

        notification._deliveries.Add(NotificationDelivery.CreateDeliveredInApp(notification.Id, utcNow));

        if (emitDomainEvent)
        {
            notification.RaiseDomainEvent(new NotificationDispatchedDomainEvent(
                notification.Id,
                notification.DeduplicationKey.Value,
                notification.TriggerType,
                notification.Severity,
                notification.RecipientScope,
                notification.SubjectEntityType,
                notification.SubjectEntityId,
                utcNow));
        }

        return notification;
    }

    public void MarkRead(string actorId, DateTimeOffset utcNow)
    {
        if (IsRead)
        {
            return;
        }

        IsRead = true;
        ReadByActorId = string.IsNullOrWhiteSpace(actorId) ? "unknown" : actorId.Trim();
        ReadAtUtc = utcNow;
    }

    public void Dismiss(string actorId, DateTimeOffset utcNow)
    {
        MarkRead(actorId, utcNow);
        IsDismissed = true;
    }

    public NotificationDelivery RecordDeliveryAttempt(NotificationDelivery delivery)
    {
        ArgumentNullException.ThrowIfNull(delivery);
        if (delivery.NotificationId != Id)
        {
            throw new DomainException("NOTIFICATION_DELIVERY_MISMATCH", "Delivery attempt does not belong to this notification.");
        }

        _deliveries.Add(delivery);
        return delivery;
    }
}
