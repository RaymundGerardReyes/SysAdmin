using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Notifications.Deliveries.Queries.ListUserNotifications;

public sealed class ListUserNotificationsHandler(
    INotificationRepository notificationRepository,
    ICurrentActorContext actorContext)
    : IQueryHandler<ListUserNotificationsQuery, NotificationInboxPageDto>
{
    public async Task<Result<NotificationInboxPageDto>> HandleAsync(
        ListUserNotificationsQuery query,
        CancellationToken ct) =>
        Result<NotificationInboxPageDto>.Success(
            await notificationRepository.ListUserInboxAsync(
                actorContext.ActorId,
                actorContext.Roles,
                query.UnreadOnly,
                query.Cursor,
                query.Limit,
                ct));
}
