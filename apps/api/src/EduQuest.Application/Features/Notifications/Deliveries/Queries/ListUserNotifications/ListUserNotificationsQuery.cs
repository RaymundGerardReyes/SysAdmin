using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Notifications.Deliveries;
using FluentValidation;

namespace EduQuest.Application.Features.Notifications.Deliveries.Queries.ListUserNotifications;

public sealed record ListUserNotificationsQuery(
    bool UnreadOnly = false,
    string? Cursor = null,
    int Limit = 25)
    : IQuery<NotificationInboxPageDto>
{
    public string QueryName => "Notifications.ListUserNotifications";
    public string? TargetEntityType => nameof(Notification);
}

public sealed class ListUserNotificationsValidator : AbstractValidator<ListUserNotificationsQuery>
{
    public ListUserNotificationsValidator() => RuleFor(x => x.Limit).InclusiveBetween(1, 100);
}
