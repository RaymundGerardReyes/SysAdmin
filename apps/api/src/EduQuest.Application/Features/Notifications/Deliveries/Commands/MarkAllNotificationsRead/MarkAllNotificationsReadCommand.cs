using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Notifications.Deliveries;
using FluentValidation;

namespace EduQuest.Application.Features.Notifications.Deliveries.Commands.MarkAllNotificationsRead;

public sealed record MarkAllNotificationsReadDto(
    int UpdatedCount,
    DateTimeOffset MarkedAtUtc);

public sealed record MarkAllNotificationsReadCommand(string IdempotencyKey)
    : IControlledCommand<MarkAllNotificationsReadDto>
{
    public string CommandName => "Notifications.MarkAllNotificationsRead";
    public string? TargetEntityType => nameof(Notification);
}

public sealed class MarkAllNotificationsReadValidator : AbstractValidator<MarkAllNotificationsReadCommand>
{
    public MarkAllNotificationsReadValidator()
    {
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class MarkAllNotificationsReadHandler(
    INotificationRepository notificationRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<MarkAllNotificationsReadCommand, MarkAllNotificationsReadDto>
{
    public async Task<Result<MarkAllNotificationsReadDto>> HandleAsync(
        MarkAllNotificationsReadCommand command,
        CancellationToken ct)
    {
        var scopes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "*", actorContext.ActorId };
        foreach (var role in actorContext.Roles)
        {
            if (!string.IsNullOrWhiteSpace(role))
            {
                scopes.Add(role.Trim());
            }
        }

        var utcNow = timeProvider.GetUtcNow();
        var updatedCount = await notificationRepository.MarkAllReadForActorAsync(
            actorContext.ActorId,
            scopes,
            utcNow,
            ct);

        return new MarkAllNotificationsReadDto(updatedCount, utcNow);
    }
}
