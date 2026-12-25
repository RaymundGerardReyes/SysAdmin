using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.Users;
using FluentValidation;

namespace EduQuest.Application.Features.Identity.AccessControl.Commands;

public sealed record AssignUserRoleCommand(
    Guid UserId,
    Guid RoleId,
    string IdempotencyKey) : IControlledCommand<UserRoleChangedDto>
{
    public string CommandName => "Identity.AssignUserRole";
    public string? TargetEntityType => nameof(ApplicationUser);
    public string? TargetEntityId => UserId.ToString();
}

public sealed record UserRoleChangedDto(Guid UserId, Guid RoleId, bool Changed);

public sealed class AssignUserRoleValidator : AbstractValidator<AssignUserRoleCommand>
{
    public AssignUserRoleValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.RoleId).NotEmpty();
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class AssignUserRoleHandler(
    IAccessControlRepository accessControlRepository,
    IApplicationUserRepository userRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<AssignUserRoleCommand, UserRoleChangedDto>
{
    public async Task<Result<UserRoleChangedDto>> HandleAsync(AssignUserRoleCommand command, CancellationToken ct)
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

        var actorUserId = await userRepository.ResolveActorUserIdAsync(actorContext.ActorId, actorContext.SessionId, ct);
        if (!actorUserId.HasValue)
        {
            return Error.Forbidden("AUTHZ_ACTOR_UNKNOWN", "Authenticated actor could not be resolved.");
        }

        var actorPermissions = await accessControlRepository.GetEffectivePermissionCodesForUserAsync(actorUserId.Value, ct);
        if (!actorPermissions.Contains(PermissionCatalog.WildcardSuperAdmin))
        {
            var rolePermissions = await accessControlRepository.GetRolePermissionCodesAsync(role.Id, ct);
            var escalated = rolePermissions
                .Where(c => c == PermissionCatalog.WildcardSuperAdmin || !actorPermissions.Contains(c))
                .OrderBy(c => c, StringComparer.Ordinal)
                .ToArray();

            if (escalated.Length > 0)
            {
                return Error.Forbidden(
                    "AUTHZ_PRIVILEGE_ESCALATION_BLOCKED",
                    $"Cannot assign a role containing permissions not held by the current actor: {string.Join(", ", escalated)}.");
            }
        }

        var changed = await accessControlRepository.AssignUserRoleAsync(
            targetUser.Id,
            role.Id,
            timeProvider.GetUtcNow(),
            ct);

        return new UserRoleChangedDto(targetUser.Id, role.Id, changed);
    }
}
