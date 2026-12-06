using EduQuest.Domain.Common;

namespace EduQuest.Domain.Notifications.Deliveries;

/// <summary>
/// Strictly append-only delivery attempt log for a Notification.
/// </summary>
public sealed class NotificationDelivery : EntityBase<Guid>
{
    public const string InAppChannel = "InApp";
    public const string GoogleChatChannel = "GoogleChat";

    private NotificationDelivery(
        Guid id,
        Guid notificationId,
        string channel,
        int attemptNumber,
        DeliveryChannelStatus status,
        string? errorCode,
        string? errorMessage,
        DateTimeOffset attemptedAtUtc,
        Guid? externalRequestId,
        string? externalMessageId,
        string? externalSpaceName)
        : base(id)
    {
        NotificationId = notificationId;
        Channel = channel;
        AttemptNumber = attemptNumber;
        Status = status;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
        AttemptedAtUtc = attemptedAtUtc;
        ExternalRequestId = externalRequestId;
        ExternalMessageId = externalMessageId;
        ExternalSpaceName = externalSpaceName;
    }

    private NotificationDelivery()
    {
        Channel = InAppChannel;
    }

    public Guid NotificationId { get; private set; }
    public string Channel { get; private set; }
    public int AttemptNumber { get; private set; }
    public DeliveryChannelStatus Status { get; private set; }
    public string? ErrorCode { get; private set; }
    public string? ErrorMessage { get; private set; }
    public DateTimeOffset AttemptedAtUtc { get; private set; }
    public Guid? ExternalRequestId { get; private set; }
    public string? ExternalMessageId { get; private set; }
    public string? ExternalSpaceName { get; private set; }

    public static NotificationDelivery CreateDeliveredInApp(Guid notificationId, DateTimeOffset utcNow) =>
        new(
            Guid.CreateVersion7(),
            notificationId,
            channel: InAppChannel,
            attemptNumber: 1,
            status: DeliveryChannelStatus.Delivered,
            errorCode: null,
            errorMessage: null,
            attemptedAtUtc: utcNow,
            externalRequestId: null,
            externalMessageId: null,
            externalSpaceName: null);

    public static NotificationDelivery CreatePendingExternal(
        Guid notificationId,
        string channel,
        int attemptNumber,
        Guid externalRequestId,
        string? externalSpaceName,
        DateTimeOffset utcNow) =>
        CreateExternalAttempt(
            notificationId, channel, attemptNumber, DeliveryChannelStatus.Pending,
            externalRequestId, externalMessageId: null, externalSpaceName, errorCode: null, errorMessage: null, utcNow);

    public static NotificationDelivery CreateDeliveredExternal(
        Guid notificationId,
        string channel,
        int attemptNumber,
        Guid externalRequestId,
        string externalMessageId,
        string? externalSpaceName,
        DateTimeOffset utcNow) =>
        CreateExternalAttempt(
            notificationId, channel, attemptNumber, DeliveryChannelStatus.Delivered,
            externalRequestId, externalMessageId, externalSpaceName, errorCode: null, errorMessage: null, utcNow);

    public static NotificationDelivery CreateFailedExternal(
        Guid notificationId,
        string channel,
        int attemptNumber,
        Guid externalRequestId,
        string errorCode,
        string? errorMessage,
        string? externalSpaceName,
        DateTimeOffset utcNow) =>
        CreateExternalAttempt(
            notificationId, channel, attemptNumber, DeliveryChannelStatus.Failed,
            externalRequestId, externalMessageId: null, externalSpaceName, errorCode, errorMessage, utcNow);

    public static NotificationDelivery CreateSuppressedExternal(
        Guid notificationId,
        string channel,
        int attemptNumber,
        Guid externalRequestId,
        string errorCode,
        string? errorMessage,
        string? externalSpaceName,
        DateTimeOffset utcNow) =>
        CreateExternalAttempt(
            notificationId, channel, attemptNumber, DeliveryChannelStatus.Suppressed,
            externalRequestId, externalMessageId: null, externalSpaceName, errorCode, errorMessage, utcNow);

    private static NotificationDelivery CreateExternalAttempt(
        Guid notificationId,
        string channel,
        int attemptNumber,
        DeliveryChannelStatus status,
        Guid externalRequestId,
        string? externalMessageId,
        string? externalSpaceName,
        string? errorCode,
        string? errorMessage,
        DateTimeOffset utcNow)
    {
        if (notificationId == Guid.Empty)
            throw new DomainException("NOTIFICATION_ID_REQUIRED", "NotificationId is required.");
        if (string.IsNullOrWhiteSpace(channel))
            throw new DomainException("NOTIFICATION_CHANNEL_REQUIRED", "Notification delivery channel is required.");
        if (attemptNumber < 1)
            throw new DomainException("NOTIFICATION_ATTEMPT_INVALID", "Attempt number must be >= 1.");
        if (externalRequestId == Guid.Empty)
            throw new DomainException("EXTERNAL_REQUEST_ID_REQUIRED", "Stable external RequestId is required for idempotent external dispatch.");

        return new NotificationDelivery(
            Guid.CreateVersion7(),
            notificationId,
            channel.Trim(),
            attemptNumber,
            status,
            Truncate(errorCode, 64),
            Truncate(errorMessage, 500),
            utcNow,
            externalRequestId,
            Truncate(externalMessageId, 256),
            Truncate(externalSpaceName, 128));
    }

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}
