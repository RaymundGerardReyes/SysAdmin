using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Notifications.Deliveries;
using FluentValidation;

namespace EduQuest.Application.Features.Notifications.Deliveries.Commands.DismissNotification;

public sealed record NotificationDismissedDto(
    Guid NotificationId,
    bool IsRead,
    bool IsDismissed,
    long RowVersion);

public sealed record DismissNotificationCommand(
    Guid NotificationId,
    long ExpectedRowVersion,
    string IdempotencyKey)
    : IControlledCommand<NotificationDismissedDto>
{
    public string CommandName => "Notifications.DismissNotification";
    public string? TargetEntityType => nameof(Notification);
    public string? TargetEntityId => NotificationId.ToString();
}

public sealed class DismissNotificationValidator : AbstractValidator<DismissNotificationCommand>
{
    public DismissNotificationValidator()
    {
        RuleFor(x => x.NotificationId).NotEmpty();
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class DismissNotificationHandler(
    INotificationRepository notificationRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<DismissNotificationCommand, NotificationDismissedDto>
{
    public async Task<Result<NotificationDismissedDto>> HandleAsync(
        DismissNotificationCommand command,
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

        notification.Dismiss(actorContext.ActorId, timeProvider.GetUtcNow());

        return new NotificationDismissedDto(
            notification.Id,
            notification.IsRead,
            notification.IsDismissed,
            notification.RowVersion + 1);
    }
}
