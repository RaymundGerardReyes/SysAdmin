using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.AccessControl;
using EduQuest.Domain.Identity.Users;
using FluentValidation;

namespace EduQuest.Application.Features.Identity.AccessControl.Commands;

// 1. CreateRole
public sealed record CreateRoleCommand(
    string Code,
    string Name,
    string Description,
    string IdempotencyKey) : IControlledCommand<RoleCreatedDto>
{
    public string CommandName => "Identity.CreateRole";
    public string? TargetEntityType => nameof(Role);
}

public sealed record RoleCreatedDto(Guid Id, string Code, string Name, long RowVersion);

public sealed class CreateRoleValidator : AbstractValidator<CreateRoleCommand>
{
    public CreateRoleValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(64).Matches(@"^[A-Z0-9_]+$");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(300);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class CreateRoleHandler(IAccessControlRepository accessControlRepository)
    : IControlledCommandHandler<CreateRoleCommand, RoleCreatedDto>
{
    public async Task<Result<RoleCreatedDto>> HandleAsync(CreateRoleCommand command, CancellationToken ct)
    {
        var normalizedCode = command.Code.Trim().ToUpperInvariant();
        if (await accessControlRepository.ExistsRoleByCodeAsync(normalizedCode, ct))
        {
            return Error.Conflict("ROLE_CODE_EXISTS", $"Role '{normalizedCode}' already exists.");
        }

        var role = Role.Create(normalizedCode, command.Name, command.Description);
        await accessControlRepository.AddRoleAsync(role, ct);
        return new RoleCreatedDto(role.Id, role.Code, role.Name, role.RowVersion);
    }
}

// 2. SetRolePermissions (with privilege-escalation & last-super-admin lockout guards)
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

// 3. AssignUserRole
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

// 4. RevokeUserRole (with last-super-admin lockout guard)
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

// 5. CreateResourcePolicy
public sealed record CreateResourcePolicyCommand(
    Guid ApplicationUserId,
    string OperationCode,
    string ResourceType,
    string ResourceIdPattern,
    PolicyEffect Effect,
    string AuditReason,
    string IdempotencyKey) : IControlledCommand<ResourcePolicyDto>
{
    public string CommandName => "Identity.CreateResourcePolicy";
    public string? TargetEntityType => nameof(ResourcePolicy);
    public string? TargetEntityId => ApplicationUserId.ToString();
}

public sealed class CreateResourcePolicyValidator : AbstractValidator<CreateResourcePolicyCommand>
{
    public CreateResourcePolicyValidator()
    {
        RuleFor(x => x.ApplicationUserId).NotEmpty();
        RuleFor(x => x.OperationCode)
            .NotEmpty()
            .MaximumLength(120)
            .Must(code => code == PermissionCatalog.WildcardSuperAdmin || PermissionCatalog.KnownCodes.Contains(code))
            .WithMessage("OperationCode must be '*' or a known permission code from PermissionCatalog.");
        RuleFor(x => x.ResourceType).NotEmpty().MaximumLength(80);
        RuleFor(x => x.ResourceIdPattern).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Effect).IsInEnum();
        RuleFor(x => x.AuditReason).NotEmpty().MinimumLength(10).MaximumLength(500);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class CreateResourcePolicyHandler(
    IAccessControlRepository accessControlRepository,
    IApplicationUserRepository userRepository,
    ICurrentActorContext actorContext)
    : IControlledCommandHandler<CreateResourcePolicyCommand, ResourcePolicyDto>
{
    public async Task<Result<ResourcePolicyDto>> HandleAsync(CreateResourcePolicyCommand command, CancellationToken ct)
    {
        var user = await userRepository.GetByIdAsync(command.ApplicationUserId, ct);
        if (user is null)
        {
            return Error.NotFound("USER_NOT_FOUND", "Target application user was not found.");
        }

        var normalizedOp = command.OperationCode.Trim();
        if (command.Effect == PolicyEffect.Allow)
        {
            var actorUserId = await userRepository.ResolveActorUserIdAsync(actorContext.ActorId, actorContext.SessionId, ct);
            if (!actorUserId.HasValue)
            {
                return Error.Forbidden("AUTHZ_ACTOR_UNKNOWN", "Authenticated actor could not be resolved.");
            }

            var actorPermissions = await accessControlRepository.GetEffectivePermissionCodesForUserAsync(actorUserId.Value, ct);
            if (!actorPermissions.Contains(PermissionCatalog.WildcardSuperAdmin)
                && (normalizedOp == PermissionCatalog.WildcardSuperAdmin || !actorPermissions.Contains(normalizedOp)))
            {
                return Error.Forbidden(
                    "AUTHZ_PRIVILEGE_ESCALATION_BLOCKED",
                    $"Cannot create an Allow resource policy for '{normalizedOp}', which is not held by the current actor.");
            }
        }

        var policy = ResourcePolicy.Create(
            command.ApplicationUserId,
            normalizedOp,
            command.ResourceType,
            command.ResourceIdPattern,
            command.Effect);

        await accessControlRepository.AddResourcePolicyAsync(policy, ct);
        return new ResourcePolicyDto(
            policy.Id,
            policy.ApplicationUserId,
            policy.OperationCode,
            policy.ResourceType,
            policy.ResourceIdPattern,
            policy.Effect.ToString(),
            policy.RowVersion,
            policy.CreatedAtUtc);
    }
}

// 6. DeleteResourcePolicy
public sealed record DeleteResourcePolicyCommand(
    Guid PolicyId,
    string AuditReason,
    string IdempotencyKey) : IControlledCommand<Unit>
{
    public string CommandName => "Identity.DeleteResourcePolicy";
    public string? TargetEntityType => nameof(ResourcePolicy);
    public string? TargetEntityId => PolicyId.ToString();
}

public sealed class DeleteResourcePolicyValidator : AbstractValidator<DeleteResourcePolicyCommand>
{
    public DeleteResourcePolicyValidator()
    {
        RuleFor(x => x.PolicyId).NotEmpty();
        RuleFor(x => x.AuditReason).NotEmpty().MinimumLength(10).MaximumLength(500);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class DeleteResourcePolicyHandler(IAccessControlRepository accessControlRepository)
    : IControlledCommandHandler<DeleteResourcePolicyCommand, Unit>
{
    public async Task<Result<Unit>> HandleAsync(DeleteResourcePolicyCommand command, CancellationToken ct)
    {
        var policy = await accessControlRepository.GetResourcePolicyByIdAsync(command.PolicyId, ct);
        if (policy is null)
        {
            return Error.NotFound("RESOURCE_POLICY_NOT_FOUND", "Resource policy was not found.");
        }

        await accessControlRepository.DeleteResourcePolicyAsync(policy, ct);
        return Unit.Value;
    }
}
