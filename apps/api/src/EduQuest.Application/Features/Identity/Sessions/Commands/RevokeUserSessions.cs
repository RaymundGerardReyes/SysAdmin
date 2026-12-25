using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Identity.Sessions.Commands;

public sealed record RevokeUserSessionsCommand(
    Guid TargetUserId,
    string AuditReason,
    string IdempotencyKey)
    : IControlledCommand<SessionRevocationResultDto>
{
    public string CommandName => "Identity.RevokeUserSessions";
    public string? TargetEntityType => "ApplicationUser";
    public string? TargetEntityId => TargetUserId.ToString();
}

public sealed record SessionRevocationResultDto(
    Guid TargetUserId,
    int RevokedSessionCount,
    DateTimeOffset RevokedAtUtc);

public sealed class RevokeUserSessionsValidator : AbstractValidator<RevokeUserSessionsCommand>
{
    public RevokeUserSessionsValidator()
    {
        RuleFor(x => x.TargetUserId).NotEmpty();
        RuleFor(x => x.AuditReason).NotEmpty().MinimumLength(5).MaximumLength(500);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class RevokeUserSessionsHandler(
    IApplicationUserRepository userRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<RevokeUserSessionsCommand, SessionRevocationResultDto>
{
    public async Task<Result<SessionRevocationResultDto>> HandleAsync(
        RevokeUserSessionsCommand command,
        CancellationToken ct)
    {
        var user = await userRepository.GetByIdWithAuthAndSessionsAsync(command.TargetUserId, ct);
        if (user is null)
        {
            return Error.NotFound("USER_NOT_FOUND", "Target application user was not found.");
        }

        var utcNow = timeProvider.GetUtcNow();
        var revoked = user.RevokeAllSessions(command.AuditReason, actorContext.ActorId, utcNow);

        return new SessionRevocationResultDto(user.Id, revoked, utcNow);
    }
}
