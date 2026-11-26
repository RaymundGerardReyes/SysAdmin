using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Domain.Notifications.Deliveries;
using FluentValidation;

namespace EduQuest.Application.Features.Notifications.Deliveries.Commands.EvaluateFutureDueNotifications;

public sealed record EvaluateFutureDueNotificationsCommand(string IdempotencyKey)
    : IControlledCommand<FutureDueSweepResultDto>
{
    public string CommandName => "Notifications.EvaluateFutureDueNotifications";
    public string? TargetEntityType => nameof(Notification);
}

public sealed record FutureDueSweepResultDto(
    DateOnly EvaluatedDate,
    int SubscriptionsInspected,
    int NotificationsCreated,
    int DeduplicatedSkips);

public sealed class EvaluateFutureDueNotificationsValidator : AbstractValidator<EvaluateFutureDueNotificationsCommand>
{
    public EvaluateFutureDueNotificationsValidator() =>
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
}
