using EduQuest.Domain.Identity.AccessControl;

namespace EduQuest.Application.Abstractions.Persistence;

public sealed record RoleSummaryDto(
    Guid Id,
    string Code,
    string Name,
    string Description,
    long RowVersion,
    IReadOnlyCollection<string> PermissionCodes);

public sealed record PermissionSummaryDto(
    Guid Id,
    string Code,
    string Module,
    string Description);

public sealed record ResourcePolicyDto(
    Guid Id,
    Guid ApplicationUserId,
    string OperationCode,
    string ResourceType,
    string ResourceIdPattern,
    string Effect,
    long RowVersion,
    DateTimeOffset CreatedAtUtc);

public interface IAccessControlRepository
{
    Task<IReadOnlyList<RoleSummaryDto>> ListRolesAsync(CancellationToken ct);
    Task<IReadOnlyList<PermissionSummaryDto>> ListPermissionsAsync(string? module, CancellationToken ct);
    Task<IReadOnlySet<string>> GetPermissionCodesByIdsAsync(IReadOnlyCollection<Guid> permissionIds, CancellationToken ct);
    Task<IReadOnlySet<string>> GetEffectivePermissionCodesForUserAsync(Guid userId, CancellationToken ct);
    Task<IReadOnlySet<string>> GetRolePermissionCodesAsync(Guid roleId, CancellationToken ct);
    Task<bool> RoleHasPermissionCodeAsync(Guid roleId, string permissionCode, CancellationToken ct);
    Task<int> CountActiveSuperAdminsExcludingAsync(Guid? excludeUserId, Guid? excludeRoleId, CancellationToken ct);
    Task<Role?> GetRoleByIdAsync(Guid roleId, CancellationToken ct);
    Task<bool> ExistsRoleByCodeAsync(string normalizedCode, CancellationToken ct);
    Task AddRoleAsync(Role role, CancellationToken ct);
    Task ReplaceRolePermissionsAsync(Guid roleId, IReadOnlyCollection<Guid> permissionIds, CancellationToken ct);
    Task<bool> AssignUserRoleAsync(Guid userId, Guid roleId, DateTimeOffset assignedAtUtc, CancellationToken ct);
    Task<bool> RevokeUserRoleAsync(Guid userId, Guid roleId, CancellationToken ct);
    Task<CursorPage<ResourcePolicyDto>> ListResourcePoliciesAsync(
        Guid? userId,
        string? resourceType,
        string? cursor,
        int pageSize,
        CancellationToken ct);
    Task<ResourcePolicy?> GetResourcePolicyByIdAsync(Guid policyId, CancellationToken ct);
    Task AddResourcePolicyAsync(ResourcePolicy policy, CancellationToken ct);
    Task DeleteResourcePolicyAsync(ResourcePolicy policy, CancellationToken ct);
}
