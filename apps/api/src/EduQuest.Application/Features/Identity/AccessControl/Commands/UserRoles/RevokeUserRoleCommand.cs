using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.Users;
using FluentValidation;

namespace EduQuest.Application.Features.Identity.AccessControl.Commands;

public sealed record RevokeUserRoleCommand(
    Guid UserId,
    Guid RoleId,
    string AuditReason,
    string IdempotencyKey) : IControlledCommand<UserRoleChangedDto>
{
    public string CommandName => "Identity.RevokeUserRole";
    public string? TargetEntityType => nameof(ApplicationUser);
    public string? TargetEntityId => UserId.ToString();
}

public sealed class RevokeUserRoleValidator : AbstractValidator<RevokeUserRoleCommand>
{
    public RevokeUserRoleValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.RoleId).NotEmpty();
        RuleFor(x => x.AuditReason).NotEmpty().MinimumLength(10).MaximumLength(500);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class RevokeUserRoleHandler(
    IAccessControlRepository accessControlRepository,
    IApplicationUserRepository userRepository)
    : IControlledCommandHandler<RevokeUserRoleCommand, UserRoleChangedDto>
{
    public async Task<Result<UserRoleChangedDto>> HandleAsync(RevokeUserRoleCommand command, CancellationToken ct)
    {
        var targetUser = await userRepository.GetByIdAsync(command.UserId, ct);
        if (targetUser is null)
        {
            return Error.NotFound("USER_NOT_FOUND", "Application user was not found.");
        }

        var role = await accessControlRepository.GetRoleByIdAsync(command.RoleId, ct);
        if (role is null)
        {
            return Error.NotFound("ROLE_NOT_FOUND", "Role was not found.");
        }

        var roleGrantsWildcard = await accessControlRepository.RoleHasPermissionCodeAsync(
            role.Id,
            PermissionCatalog.WildcardSuperAdmin,
            ct);

        if (roleGrantsWildcard)
        {
            var remaining = await accessControlRepository.CountActiveSuperAdminsExcludingAsync(
                excludeUserId: targetUser.Id,
                excludeRoleId: null,
                ct: ct);

            if (remaining == 0)
            {
                return Error.PreconditionFailed(
                    "AUTHZ_LAST_SUPER_ADMIN_PROTECTED",
                    "Cannot revoke the wildcard super-admin role from the last remaining active super-admin.");
            }
        }

        var changed = await accessControlRepository.RevokeUserRoleAsync(targetUser.Id, role.Id, ct);
        return new UserRoleChangedDto(targetUser.Id, role.Id, changed);
    }
}
