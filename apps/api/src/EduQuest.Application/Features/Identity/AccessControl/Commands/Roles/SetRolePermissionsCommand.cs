using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.AccessControl;
using FluentValidation;

namespace EduQuest.Application.Features.Identity.AccessControl.Commands;

public sealed record SetRolePermissionsCommand(
    Guid RoleId,
    IReadOnlyCollection<Guid> PermissionIds,
    long ExpectedRowVersion,
    string AuditReason,
    string IdempotencyKey) : IControlledCommand<RolePermissionsUpdatedDto>
{
    public string CommandName => "Identity.SetRolePermissions";
    public string? TargetEntityType => nameof(Role);
    public string? TargetEntityId => RoleId.ToString();
}

public sealed record RolePermissionsUpdatedDto(
    Guid RoleId,
    IReadOnlyList<string> PermissionCodes,
    long RowVersion);

public sealed class SetRolePermissionsValidator : AbstractValidator<SetRolePermissionsCommand>
{
    public SetRolePermissionsValidator()
    {
        RuleFor(x => x.RoleId).NotEmpty();
        RuleFor(x => x.PermissionIds).NotNull();
        RuleForEach(x => x.PermissionIds).NotEmpty();
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.AuditReason).NotEmpty().MinimumLength(10).MaximumLength(500);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class SetRolePermissionsHandler(
    IAccessControlRepository accessControlRepository,
    IApplicationUserRepository userRepository,
    ICurrentActorContext actorContext)
    : IControlledCommandHandler<SetRolePermissionsCommand, RolePermissionsUpdatedDto>
{
    public async Task<Result<RolePermissionsUpdatedDto>> HandleAsync(
        SetRolePermissionsCommand command,
        CancellationToken ct)
    {
        var role = await accessControlRepository.GetRoleByIdAsync(command.RoleId, ct);
        if (role is null)
        {
            return Error.NotFound("ROLE_NOT_FOUND", $"Role '{command.RoleId}' was not found.");
        }

        if (role.RowVersion != command.ExpectedRowVersion)
        {
            return Error.Conflict("OPTIMISTIC_CONCURRENCY_CONFLICT", "Role was modified by another actor. Reload and retry.");
        }

        var requestedIds = command.PermissionIds.Distinct().ToArray();
        var resolvedPermissions = await accessControlRepository.GetPermissionCodesByIdsAsync(requestedIds, ct);
        if (resolvedPermissions.Count != requestedIds.Length)
        {
            return Error.Validation("IDENTITY_UNKNOWN_PERMISSION_ID", "One or more specified permission IDs do not exist.");
        }

        var actorUserId = await userRepository.ResolveActorUserIdAsync(actorContext.ActorId, actorContext.SessionId, ct);
        if (!actorUserId.HasValue)
        {
            return Error.Forbidden("AUTHZ_ACTOR_UNKNOWN", "Authenticated actor could not be resolved.");
        }

        var actorPermissions = await accessControlRepository.GetEffectivePermissionCodesForUserAsync(actorUserId.Value, ct);
        var actorIsSuperAdmin = actorPermissions.Contains(PermissionCatalog.WildcardSuperAdmin);
        if (!actorIsSuperAdmin)
        {
            var escalated = resolvedPermissions
                .Where(c => c == PermissionCatalog.WildcardSuperAdmin || !actorPermissions.Contains(c))
                .OrderBy(c => c, StringComparer.Ordinal)
                .ToArray();

            if (escalated.Length > 0)
            {
                return Error.Forbidden(
                    "AUTHZ_PRIVILEGE_ESCALATION_BLOCKED",
                    $"Cannot grant permissions not held by the current actor: {string.Join(", ", escalated)}.");
            }
        }

        var roleCurrentlyGrantsWildcard = await accessControlRepository.RoleHasPermissionCodeAsync(
            role.Id,
            PermissionCatalog.WildcardSuperAdmin,
            ct);
        var nextGrantsWildcard = resolvedPermissions.Contains(PermissionCatalog.WildcardSuperAdmin);

        if (roleCurrentlyGrantsWildcard && !nextGrantsWildcard)
        {
            var remaining = await accessControlRepository.CountActiveSuperAdminsExcludingAsync(
                excludeUserId: null,
                excludeRoleId: role.Id,
                ct: ct);

            if (remaining == 0)
            {
                return Error.PreconditionFailed(
                    "AUTHZ_LAST_SUPER_ADMIN_PROTECTED",
                    "Cannot remove wildcard super-admin permission from this role because no other active super-admin would remain.");
            }
        }

        await accessControlRepository.ReplaceRolePermissionsAsync(role.Id, requestedIds, ct);
        role.IncrementRowVersion();

        return new RolePermissionsUpdatedDto(
            role.Id,
            resolvedPermissions.OrderBy(c => c, StringComparer.Ordinal).ToArray(),
            role.RowVersion);
    }
}
