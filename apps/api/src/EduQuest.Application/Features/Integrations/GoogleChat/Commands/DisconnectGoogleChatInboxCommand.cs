using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.GoogleChat;
using FluentValidation;

namespace EduQuest.Application.Features.Integrations.GoogleChat;

public sealed record DisconnectGoogleChatInboxCommand(string IdempotencyKey)
    : IControlledCommand<GoogleChatDisconnectedDto>
{
    public string CommandName => "Integrations.DisconnectGoogleChatInbox";
    public string? TargetEntityType => nameof(GoogleChatConnection);
}

public sealed record GoogleChatDisconnectedDto(bool WasConnected, DateTimeOffset ProcessedAtUtc);

public sealed class DisconnectGoogleChatInboxValidator : AbstractValidator<DisconnectGoogleChatInboxCommand>
{
    public DisconnectGoogleChatInboxValidator()
    {
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class DisconnectGoogleChatInboxHandler(
    IGoogleChatConnectionRepository connectionRepository,
    IApplicationUserRepository userRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<DisconnectGoogleChatInboxCommand, GoogleChatDisconnectedDto>
{
    public async Task<Result<GoogleChatDisconnectedDto>> HandleAsync(
        DisconnectGoogleChatInboxCommand command,
        CancellationToken ct)
    {
        var userId = await userRepository.ResolveActorUserIdAsync(actorContext.ActorId, actorContext.SessionId, ct);
        if (!userId.HasValue)
        {
            return Error.Unauthorized("AUTHZ_ACTOR_UNKNOWN", "Authenticated user could not be resolved.");
        }

        var utcNow = timeProvider.GetUtcNow();
        var existing = await connectionRepository.GetByUserIdAsync(userId.Value, ct);
        if (existing is null || existing.Status == GoogleChatConnectionStatus.Disconnected)
        {
            return new GoogleChatDisconnectedDto(false, utcNow);
        }

        existing.Disconnect(utcNow);
        return new GoogleChatDisconnectedDto(true, utcNow);
    }
}
