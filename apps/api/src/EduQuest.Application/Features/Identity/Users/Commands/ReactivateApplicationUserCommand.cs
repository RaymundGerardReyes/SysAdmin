using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.Users;
using FluentValidation;

namespace EduQuest.Application.Features.Identity.Users.Commands;

public sealed record ReactivateApplicationUserCommand(
    Guid UserId,
    long ExpectedRowVersion,
    string AuditReason,
    string IdempotencyKey)
    : IControlledCommand<ApplicationUserReactivatedDto>
{
    public string CommandName => "Identity.ReactivateApplicationUser";
    public string? TargetEntityType => nameof(ApplicationUser);
    public string? TargetEntityId => UserId.ToString();
}

public sealed record ApplicationUserReactivatedDto(Guid Id, string Status, long RowVersion);

public sealed class ReactivateApplicationUserValidator : AbstractValidator<ReactivateApplicationUserCommand>
{
    public ReactivateApplicationUserValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.AuditReason).NotEmpty().MinimumLength(10).MaximumLength(500);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class ReactivateApplicationUserHandler(
    IApplicationUserRepository userRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<ReactivateApplicationUserCommand, ApplicationUserReactivatedDto>
{
    public async Task<Result<ApplicationUserReactivatedDto>> HandleAsync(
        ReactivateApplicationUserCommand command,
        CancellationToken ct)
    {
        var user = await userRepository.GetByIdAsync(command.UserId, ct);
        if (user is null)
        {
            return Error.NotFound("USER_NOT_FOUND", "Application user was not found.");
        }

        if (user.RowVersion != command.ExpectedRowVersion)
        {
            return Error.Conflict(
                "OPTIMISTIC_CONCURRENCY_CONFLICT",
                "Application user was modified by another actor. Reload and retry.");
        }

        if (user.EmploymentStanding == LinkedEmploymentStanding.Terminated)
        {
            return Error.BusinessRule(
                "USER_TERMINATED_CANNOT_REACTIVATE",
                "Cannot reactivate an application user whose linked employment standing is Terminated.");
        }

        var wasAlreadyActive = user.Status == ApplicationUserStatus.Active;
        user.Reactivate(command.AuditReason, actorContext.ActorId, timeProvider.GetUtcNow());

        return new ApplicationUserReactivatedDto(
            user.Id,
            user.Status.ToString(),
            wasAlreadyActive ? user.RowVersion : user.RowVersion + 1);
    }
}
