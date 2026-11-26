using EduQuest.Domain.Common;

namespace EduQuest.Domain.Notifications.Deliveries;

/// <summary>
/// Strictly append-only delivery attempt log for a Notification.
/// </summary>
public sealed class NotificationDelivery : EntityBase<Guid>
{
    private NotificationDelivery(
        Guid id,
        Guid notificationId,
        string channel,
        int attemptNumber,
        DeliveryChannelStatus status,
        string? errorCode,
        string? errorMessage,
        DateTimeOffset attemptedAtUtc)
        : base(id)
    {
        NotificationId = notificationId;
        Channel = channel;
        AttemptNumber = attemptNumber;
        Status = status;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
        AttemptedAtUtc = attemptedAtUtc;
    }

    private NotificationDelivery()
    {
        Channel = "InApp";
    }

    public Guid NotificationId { get; private set; }
    public string Channel { get; private set; }
    public int AttemptNumber { get; private set; }
    public DeliveryChannelStatus Status { get; private set; }
    public string? ErrorCode { get; private set; }
    public string? ErrorMessage { get; private set; }
    public DateTimeOffset AttemptedAtUtc { get; private set; }

    public static NotificationDelivery CreateDeliveredInApp(Guid notificationId, DateTimeOffset utcNow) =>
        new(
            Guid.CreateVersion7(),
            notificationId,
            channel: "InApp",
            attemptNumber: 1,
            status: DeliveryChannelStatus.Delivered,
            errorCode: null,
            errorMessage: null,
            attemptedAtUtc: utcNow);
}
