using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using EduQuest.Domain.Notifications.Deliveries;

namespace EduQuest.Application.Features.Notifications.Deliveries.Commands.DispatchEventNotification;

public sealed class DispatchEventNotificationHandler(
    INotificationRepository notificationRepository,
    TimeProvider timeProvider)
    : IControlledCommandHandler<DispatchEventNotificationCommand, NotificationDispatchedDto>
{
    public async Task<Result<NotificationDispatchedDto>> HandleAsync(
        DispatchEventNotificationCommand command,
        CancellationToken ct)
    {
        var dedupKey = DeduplicationKey.Create(command.DeduplicationKey);
        if (await notificationRepository.ExistsByDeduplicationKeyAsync(dedupKey, ct))
        {
            return new NotificationDispatchedDto(null, dedupKey.Value, WasDeduplicated: true);
        }

        var notification = Notification.Create(
            dedupKey,
            command.RuleCode,
            command.TriggerType,
            command.Severity,
            command.RecipientScope,
            command.Title,
            command.Message,
            command.SubjectEntityType,
            command.SubjectEntityId,
            command.ActionRoute,
            timeProvider.GetUtcNow(),
            emitDomainEvent: false);

        await notificationRepository.AddNotificationAsync(notification, ct);
        return new NotificationDispatchedDto(notification.Id, dedupKey.Value, WasDeduplicated: false);
    }
}
