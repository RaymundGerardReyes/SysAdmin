using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Identity.Users.Commands;

public sealed record SignOutCurrentSessionCommand(string IdempotencyKey)
    : IControlledCommand<SignOutSessionDto>
{
    public string CommandName => "Identity.SignOutCurrentSession";
    public string? TargetEntityType => "ApplicationSession";
}

public sealed record SignOutSessionDto(Guid SessionId, bool Revoked, DateTimeOffset ProcessedAtUtc);

public sealed class SignOutCurrentSessionValidator : AbstractValidator<SignOutCurrentSessionCommand>
{
    public SignOutCurrentSessionValidator()
    {
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class SignOutCurrentSessionHandler(
    IApplicationUserRepository userRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<SignOutCurrentSessionCommand, SignOutSessionDto>
{
    public async Task<Result<SignOutSessionDto>> HandleAsync(
        SignOutCurrentSessionCommand command,
        CancellationToken ct)
    {
        if (!actorContext.SessionId.HasValue || actorContext.SessionId.Value == Guid.Empty)
        {
            return Error.Unauthorized(
                "AUTH_SESSION_MISSING",
                "No active application session is attached to the current request.");
        }

        var utcNow = timeProvider.GetUtcNow();
        var sessionId = actorContext.SessionId.Value;

        var revoked = await userRepository.RevokeSessionDirectlyAsync(
            sessionId,
            "User self sign-out",
            actorContext.ActorId,
            utcNow,
            ct);

        return new SignOutSessionDto(sessionId, revoked, utcNow);
    }
}
