using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Notifications.Deliveries.Commands.MarkNotificationRead;

public sealed class MarkNotificationReadHandler(
    INotificationRepository notificationRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<MarkNotificationReadCommand, NotificationReadDto>
{
    public async Task<Result<NotificationReadDto>> HandleAsync(
        MarkNotificationReadCommand command,
        CancellationToken ct)
    {
        var notification = await notificationRepository.GetByIdAsync(command.NotificationId, ct);
        if (notification is null)
        {
            return Error.NotFound("NOTIFICATION_NOT_FOUND", "Notification was not found.");
        }

        if (notification.RowVersion != command.ExpectedRowVersion)
        {
            return Error.Conflict("OPTIMISTIC_CONCURRENCY_CONFLICT", "Notification modified by another actor. Reload and retry.");
        }

        var utcNow = timeProvider.GetUtcNow();
        if (command.Dismiss)
        {
            notification.Dismiss(actorContext.ActorId, utcNow);
        }
        else
        {
            notification.MarkRead(actorContext.ActorId, utcNow);
        }

        return new NotificationReadDto(
            notification.Id,
            notification.IsRead,
            notification.IsDismissed,
            notification.RowVersion + 1);
    }
}
