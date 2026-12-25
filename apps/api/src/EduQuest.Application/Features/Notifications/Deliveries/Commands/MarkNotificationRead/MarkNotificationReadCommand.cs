using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Domain.Notifications.Deliveries;
using FluentValidation;

namespace EduQuest.Application.Features.Notifications.Deliveries.Commands.MarkNotificationRead;

public sealed record MarkNotificationReadCommand(
    Guid NotificationId,
    bool Dismiss,
    long ExpectedRowVersion,
    string IdempotencyKey)
    : IControlledCommand<NotificationReadDto>
{
    public string CommandName => "Notifications.MarkNotificationRead";
    public string? TargetEntityType => nameof(Notification);
    public string? TargetEntityId => NotificationId.ToString();
}

public sealed record NotificationReadDto(
    Guid NotificationId,
    bool IsRead,
    bool IsDismissed,
    long RowVersion);

public sealed class MarkNotificationReadValidator : AbstractValidator<MarkNotificationReadCommand>
{
    public MarkNotificationReadValidator()
    {
        RuleFor(x => x.NotificationId).NotEmpty();
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}
