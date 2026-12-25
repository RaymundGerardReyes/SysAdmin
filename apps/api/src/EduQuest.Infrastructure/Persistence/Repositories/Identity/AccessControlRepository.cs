using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Security;
using EduQuest.Domain.Identity.AccessControl;
using EduQuest.Domain.Identity.Users;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Identity;

public sealed class AccessControlRepository(EduQuestDbContext dbContext) : IAccessControlRepository
{
    public async Task<IReadOnlyList<RoleSummaryDto>> ListRolesAsync(CancellationToken ct)
    {
        var roles = await dbContext.Roles
            .AsNoTracking()
            .OrderBy(r => r.Code)
            .ToListAsync(ct);

        var rolePermPairs = await (
            from rp in dbContext.RolePermissions.AsNoTracking()
            join p in dbContext.Permissions.AsNoTracking() on rp.PermissionId equals p.Id
            select new { rp.RoleId, p.Code }).ToListAsync(ct);

        var permsByRole = rolePermPairs
            .GroupBy(x => x.RoleId)
            .ToDictionary(g => g.Key, g => (IReadOnlyCollection<string>)g.Select(x => x.Code).OrderBy(c => c, StringComparer.Ordinal).ToArray());

        return roles.Select(r => new RoleSummaryDto(
            r.Id,
            r.Code,
            r.Name,
            r.Description,
            r.RowVersion,
            permsByRole.TryGetValue(r.Id, out var codes) ? codes : [])).ToArray();
    }

    public async Task<IReadOnlyList<PermissionSummaryDto>> ListPermissionsAsync(string? module, CancellationToken ct)
    {
        var query = dbContext.Permissions.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(module))
        {
            var normalized = module.Trim();
            query = query.Where(p => p.Module == normalized);
        }

        return await query
            .OrderBy(p => p.Module)
            .ThenBy(p => p.Code)
            .Select(p => new PermissionSummaryDto(p.Id, p.Code, p.Module, p.Description))
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlySet<string>> GetPermissionCodesByIdsAsync(
        IReadOnlyCollection<Guid> permissionIds,
        CancellationToken ct)
    {
        if (permissionIds.Count == 0)
        {
            return new HashSet<string>(StringComparer.Ordinal);
        }

        var codes = await dbContext.Permissions
            .AsNoTracking()
            .Where(p => permissionIds.Contains(p.Id))
            .Select(p => p.Code)
            .ToArrayAsync(ct);

        return new HashSet<string>(codes, StringComparer.Ordinal);
    }

    public async Task<IReadOnlySet<string>> GetEffectivePermissionCodesForUserAsync(Guid userId, CancellationToken ct)
    {
        var codes = await (
            from ur in dbContext.UserRoles.AsNoTracking()
            join rp in dbContext.RolePermissions.AsNoTracking() on ur.RoleId equals rp.RoleId
            join p in dbContext.Permissions.AsNoTracking() on rp.PermissionId equals p.Id
            where ur.ApplicationUserId == userId
            select p.Code).Distinct().ToArrayAsync(ct);

        return new HashSet<string>(codes, StringComparer.Ordinal);
    }

    public async Task<IReadOnlySet<string>> GetRolePermissionCodesAsync(Guid roleId, CancellationToken ct)
    {
        var codes = await (
            from rp in dbContext.RolePermissions.AsNoTracking()
            join p in dbContext.Permissions.AsNoTracking() on rp.PermissionId equals p.Id
            where rp.RoleId == roleId
            select p.Code).Distinct().ToArrayAsync(ct);

        return new HashSet<string>(codes, StringComparer.Ordinal);
    }

    public Task<bool> RoleHasPermissionCodeAsync(Guid roleId, string permissionCode, CancellationToken ct) =>
        (from rp in dbContext.RolePermissions.AsNoTracking()
         join p in dbContext.Permissions.AsNoTracking() on rp.PermissionId equals p.Id
         where rp.RoleId == roleId && p.Code == permissionCode
         select p.Id).AnyAsync(ct);

    public Task<int> CountActiveSuperAdminsExcludingAsync(
        Guid? excludeUserId,
        Guid? excludeRoleId,
        CancellationToken ct) =>
        (from ur in dbContext.UserRoles.AsNoTracking()
         join u in dbContext.ApplicationUsers.AsNoTracking() on ur.ApplicationUserId equals u.Id
         join rp in dbContext.RolePermissions.AsNoTracking() on ur.RoleId equals rp.RoleId
         join p in dbContext.Permissions.AsNoTracking() on rp.PermissionId equals p.Id
         where p.Code == PermissionCatalog.WildcardSuperAdmin
               && u.Status == ApplicationUserStatus.Active
               && (!excludeUserId.HasValue || u.Id != excludeUserId.Value)
               && (!excludeRoleId.HasValue || ur.RoleId != excludeRoleId.Value)
         select u.Id).Distinct().CountAsync(ct);

    public Task<Role?> GetRoleByIdAsync(Guid roleId, CancellationToken ct) =>
        dbContext.Roles.FirstOrDefaultAsync(r => r.Id == roleId, ct);

    public Task<bool> ExistsRoleByCodeAsync(string normalizedCode, CancellationToken ct) =>
        dbContext.Roles.AsNoTracking().AnyAsync(r => r.Code == normalizedCode, ct);

    public Task AddRoleAsync(Role role, CancellationToken ct) =>
        dbContext.Roles.AddAsync(role, ct).AsTask();

    public async Task ReplaceRolePermissionsAsync(
        Guid roleId,
        IReadOnlyCollection<Guid> permissionIds,
        CancellationToken ct)
    {
        var existing = await dbContext.RolePermissions
            .Where(rp => rp.RoleId == roleId)
            .ToListAsync(ct);

        if (existing.Count > 0)
        {
            dbContext.RolePermissions.RemoveRange(existing);
        }

        foreach (var permissionId in permissionIds.Distinct())
        {
            dbContext.RolePermissions.Add(new RolePermission
            {
                RoleId = roleId,
                PermissionId = permissionId
            });
        }
    }

    public async Task<bool> AssignUserRoleAsync(
        Guid userId,
        Guid roleId,
        DateTimeOffset assignedAtUtc,
        CancellationToken ct)
    {
        var exists = await dbContext.UserRoles
            .AsNoTracking()
            .AnyAsync(ur => ur.ApplicationUserId == userId && ur.RoleId == roleId, ct);

        if (exists)
        {
            return false;
        }

        dbContext.UserRoles.Add(new UserRole
        {
            ApplicationUserId = userId,
            RoleId = roleId,
            AssignedAtUtc = assignedAtUtc
        });
        return true;
    }

    public async Task<bool> RevokeUserRoleAsync(Guid userId, Guid roleId, CancellationToken ct)
    {
        var existing = await dbContext.UserRoles
            .FirstOrDefaultAsync(ur => ur.ApplicationUserId == userId && ur.RoleId == roleId, ct);

        if (existing is null)
        {
            return false;
        }

        dbContext.UserRoles.Remove(existing);
        return true;
    }

    public async Task<CursorPage<ResourcePolicyDto>> ListResourcePoliciesAsync(
        Guid? userId,
        string? resourceType,
        string? cursor,
        int pageSize,
        CancellationToken ct)
    {
        var bounded = Math.Clamp(pageSize, 1, 100);
        var query = dbContext.ResourcePolicies.AsNoTracking();

        if (userId.HasValue)
        {
            query = query.Where(p => p.ApplicationUserId == userId.Value);
        }

        if (!string.IsNullOrWhiteSpace(resourceType))
        {
            var rt = resourceType.Trim();
            query = query.Where(p => p.ResourceType == rt);
        }

        if (Guid.TryParse(cursor, out var cursorId))
        {
            query = query.Where(p => p.Id.CompareTo(cursorId) > 0);
        }

        var rows = await query
            .OrderBy(p => p.Id)
            .Take(bounded + 1)
            .Select(p => new ResourcePolicyDto(
                p.Id,
                p.ApplicationUserId,
                p.OperationCode,
                p.ResourceType,
                p.ResourceIdPattern,
                p.Effect.ToString(),
                p.RowVersion,
                p.CreatedAtUtc))
            .ToListAsync(ct);

        var hasMore = rows.Count > bounded;
        var items = hasMore ? rows.Take(bounded).ToArray() : rows.ToArray();
        var nextCursor = hasMore ? items[^1].Id.ToString() : null;
        return new CursorPage<ResourcePolicyDto>(items, nextCursor, hasMore);
    }

    public Task<ResourcePolicy?> GetResourcePolicyByIdAsync(Guid policyId, CancellationToken ct) =>
        dbContext.ResourcePolicies.FirstOrDefaultAsync(p => p.Id == policyId, ct);

    public Task AddResourcePolicyAsync(ResourcePolicy policy, CancellationToken ct) =>
        dbContext.ResourcePolicies.AddAsync(policy, ct).AsTask();

    public Task DeleteResourcePolicyAsync(ResourcePolicy policy, CancellationToken ct)
    {
        dbContext.ResourcePolicies.Remove(policy);
        return Task.CompletedTask;
    }
}
