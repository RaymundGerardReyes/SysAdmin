using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.Users;
using FluentValidation;

namespace EduQuest.Application.Features.Identity.Users.Commands;

public sealed record SuspendApplicationUserCommand(
    Guid UserId,
    long ExpectedRowVersion,
    string AuditReason,
    string IdempotencyKey)
    : IControlledCommand<ApplicationUserSuspendedDto>
{
    public string CommandName => "Identity.SuspendApplicationUser";
    public string? TargetEntityType => nameof(ApplicationUser);
    public string? TargetEntityId => UserId.ToString();
}

public sealed record ApplicationUserSuspendedDto(
    Guid Id,
    string Status,
    int RevokedSessionCount,
    long RowVersion);

public sealed class SuspendApplicationUserValidator : AbstractValidator<SuspendApplicationUserCommand>
{
    public SuspendApplicationUserValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.AuditReason).NotEmpty().MinimumLength(10).MaximumLength(500);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class SuspendApplicationUserHandler(
    IApplicationUserRepository userRepository,
    IAccessControlRepository accessControlRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<SuspendApplicationUserCommand, ApplicationUserSuspendedDto>
{
    public async Task<Result<ApplicationUserSuspendedDto>> HandleAsync(
        SuspendApplicationUserCommand command,
        CancellationToken ct)
    {
        var user = await userRepository.GetByIdWithAuthAndSessionsAsync(command.UserId, ct);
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

        var targetPermissions = await accessControlRepository.GetEffectivePermissionCodesForUserAsync(user.Id, ct);
        if (targetPermissions.Contains(PermissionCatalog.WildcardSuperAdmin))
        {
            var remaining = await accessControlRepository.CountActiveSuperAdminsExcludingAsync(
                excludeUserId: user.Id,
                excludeRoleId: null,
                ct: ct);

            if (remaining == 0)
            {
                return Error.PreconditionFailed(
                    "AUTHZ_LAST_SUPER_ADMIN_PROTECTED",
                    "Cannot suspend the last remaining active super-admin.");
            }
        }

        var wasAlreadySuspended = user.Status == ApplicationUserStatus.Suspended;
        var revokedCount = user.Suspend(command.AuditReason, actorContext.ActorId, timeProvider.GetUtcNow());

        return new ApplicationUserSuspendedDto(
            user.Id,
            user.Status.ToString(),
            revokedCount,
            wasAlreadySuspended && revokedCount == 0 ? user.RowVersion : user.RowVersion + 1);
    }
}
