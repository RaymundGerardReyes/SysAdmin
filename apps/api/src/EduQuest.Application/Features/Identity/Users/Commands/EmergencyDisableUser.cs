using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Identity.Users.Commands;

public sealed record EmergencyDisableUserCommand(
    Guid TargetUserId,
    string AuditReason,
    string IdempotencyKey)
    : IControlledCommand<EmergencyDisableResultDto>
{
    public string CommandName => "Identity.EmergencyDisableUser";
    public string? TargetEntityType => "ApplicationUser";
    public string? TargetEntityId => TargetUserId.ToString();
}

public sealed record EmergencyDisableResultDto(
    Guid TargetUserId,
    string NewStatus,
    int RevokedSessionCount,
    DateTimeOffset DisabledAtUtc);

public sealed class EmergencyDisableUserValidator : AbstractValidator<EmergencyDisableUserCommand>
{
    public EmergencyDisableUserValidator()
    {
        RuleFor(x => x.TargetUserId).NotEmpty();
        RuleFor(x => x.AuditReason).NotEmpty().MinimumLength(10).MaximumLength(500);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class EmergencyDisableUserHandler(
    IApplicationUserRepository userRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<EmergencyDisableUserCommand, EmergencyDisableResultDto>
{
    public async Task<Result<EmergencyDisableResultDto>> HandleAsync(
        EmergencyDisableUserCommand command,
        CancellationToken ct)
    {
        var user = await userRepository.GetByIdWithAuthAndSessionsAsync(command.TargetUserId, ct);
        if (user is null)
        {
            return Error.NotFound("USER_NOT_FOUND", "Target application user was not found.");
        }

        var utcNow = timeProvider.GetUtcNow();
        var revoked = user.EmergencyDisable(command.AuditReason, actorContext.ActorId, utcNow);

        return new EmergencyDisableResultDto(
            TargetUserId: user.Id,
            NewStatus: user.Status.ToString(),
            RevokedSessionCount: revoked,
            DisabledAtUtc: utcNow);
    }
}
