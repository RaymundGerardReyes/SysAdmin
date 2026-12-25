using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Domain.Notifications.Deliveries;
using EduQuest.Domain.Notifications.Rules;
using FluentValidation;

namespace EduQuest.Application.Features.Notifications.Deliveries.Commands.DispatchEventNotification;

public sealed record DispatchEventNotificationCommand(
    string DeduplicationKey,
    string? RuleCode,
    NotificationTriggerType TriggerType,
    NotificationSeverity Severity,
    string RecipientScope,
    string Title,
    string Message,
    string SubjectEntityType,
    string SubjectEntityId,
    string ActionRoute,
    string IdempotencyKey)
    : IControlledCommand<NotificationDispatchedDto>
{
    public string CommandName => "Notifications.DispatchEventNotification";
    public string? TargetEntityType => nameof(Notification);
}

public sealed record NotificationDispatchedDto(
    Guid? NotificationId,
    string DeduplicationKey,
    bool WasDeduplicated);

public sealed class DispatchEventNotificationValidator : AbstractValidator<DispatchEventNotificationCommand>
{
    public DispatchEventNotificationValidator()
    {
        RuleFor(x => x.DeduplicationKey).NotEmpty().MaximumLength(192);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Message).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.SubjectEntityType).NotEmpty().MaximumLength(100);
        RuleFor(x => x.SubjectEntityId).NotEmpty().MaximumLength(128);
        RuleFor(x => x.ActionRoute).NotEmpty().MaximumLength(256);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}
