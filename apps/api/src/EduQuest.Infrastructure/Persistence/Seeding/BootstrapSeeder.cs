using EduQuest.Application.Security;
using EduQuest.Domain.Identity.AccessControl;
using EduQuest.Domain.Identity.Users;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace EduQuest.Infrastructure.Persistence.Seeding;

public sealed record BootstrapSeedResult(
    int PermissionsInserted,
    int RolesCreated,
    int RolePermissionsAdded,
    bool SuperAdminCreated,
    string Message);

/// <summary>
/// Idempotently initializes default RBAC roles and the first super-admin on a fresh database.
/// Refuses to create another super-admin if an active wildcard super-admin already exists.
/// </summary>
public sealed class BootstrapSeeder(
    EduQuestDbContext dbContext,
    PermissionCatalogSeeder permissionSeeder,
    IConfiguration configuration,
    TimeProvider timeProvider)
{
    public async Task<BootstrapSeedResult> SeedAsync(CancellationToken ct = default)
    {
        var permsInserted = await permissionSeeder.SeedAsync(ct);

        var wildcard = await dbContext.Permissions
            .FirstOrDefaultAsync(p => p.Code == PermissionCatalog.WildcardSuperAdmin, ct);
        if (wildcard is null)
        {
            wildcard = Permission.Create(
                PermissionCatalog.WildcardSuperAdmin,
                "System",
                "Wildcard super-admin permission granting unrestricted access.");
            dbContext.Permissions.Add(wildcard);
            await dbContext.SaveChangesAsync(ct);
            permsInserted++;
        }

        var permByCode = await dbContext.Permissions
            .AsNoTracking()
            .ToDictionaryAsync(p => p.Code, p => p.Id, StringComparer.Ordinal, ct);

        var existingRoles = await dbContext.Roles.ToListAsync(ct);
        var roleByCode = existingRoles.ToDictionary(r => r.Code, StringComparer.OrdinalIgnoreCase);

        var rolesCreated = 0;
        foreach (var def in RoleCatalog.All)
        {
            if (roleByCode.ContainsKey(def.Code)) continue;
            var role = Role.Create(def.Code, def.Name, def.Description);
            dbContext.Roles.Add(role);
            roleByCode[role.Code] = role;
            rolesCreated++;
        }

        if (rolesCreated > 0)
            await dbContext.SaveChangesAsync(ct);

        var existingRp = await dbContext.RolePermissions
            .AsNoTracking()
            .Select(rp => new { rp.RoleId, rp.PermissionId })
            .ToListAsync(ct);
        var existingRpSet = existingRp.Select(x => (x.RoleId, x.PermissionId)).ToHashSet();

        var rpAdded = 0;
        foreach (var def in RoleCatalog.All)
        {
            var role = roleByCode[def.Code];
            foreach (var code in def.PermissionCodes)
            {
                if (!permByCode.TryGetValue(code, out var permId)) continue;
                if (!existingRpSet.Add((role.Id, permId))) continue;
                dbContext.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = permId });
                rpAdded++;
            }
        }

        if (rpAdded > 0)
            await dbContext.SaveChangesAsync(ct);

        var hasActiveSuperAdmin = await (
            from ur in dbContext.UserRoles.AsNoTracking()
            join u in dbContext.ApplicationUsers.AsNoTracking() on ur.ApplicationUserId equals u.Id
            join rp in dbContext.RolePermissions.AsNoTracking() on ur.RoleId equals rp.RoleId
            join p in dbContext.Permissions.AsNoTracking() on rp.PermissionId equals p.Id
            where u.Status == ApplicationUserStatus.Active && p.Code == PermissionCatalog.WildcardSuperAdmin
            select u.Id).AnyAsync(ct);

        if (hasActiveSuperAdmin)
        {
            return new BootstrapSeedResult(
                permsInserted,
                rolesCreated,
                rpAdded,
                SuperAdminCreated: false,
                Message: "Active super-admin already exists; skipped initial super-admin creation.");
        }

        var rawEmail = configuration["EDUQUEST_BOOTSTRAP_ADMIN_EMAIL"]?.Trim();
        if (string.IsNullOrWhiteSpace(rawEmail))
        {
            throw new InvalidOperationException(
                "EDUQUEST_BOOTSTRAP_ADMIN_EMAIL is required to bootstrap the first super-admin.");
        }

        var normalizedEmail = rawEmail.ToLowerInvariant();
        var displayName = configuration["EDUQUEST_BOOTSTRAP_ADMIN_NAME"]?.Trim();
        if (string.IsNullOrWhiteSpace(displayName))
            displayName = "System Administrator";

        var adminUser = await dbContext.ApplicationUsers
            .FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, ct);

        if (adminUser is null)
        {
            adminUser = ApplicationUser.Create(
                UserBusinessId.Create("USR-ADMIN01"),
                normalizedEmail,
                displayName);
            dbContext.ApplicationUsers.Add(adminUser);
            await dbContext.SaveChangesAsync(ct);
        }

        var adminRole = roleByCode["ADMIN"];
        var alreadyAssigned = await dbContext.UserRoles
            .AnyAsync(ur => ur.ApplicationUserId == adminUser.Id && ur.RoleId == adminRole.Id, ct);

        if (!alreadyAssigned)
        {
            dbContext.UserRoles.Add(new UserRole
            {
                ApplicationUserId = adminUser.Id,
                RoleId = adminRole.Id,
                AssignedAtUtc = timeProvider.GetUtcNow()
            });
            await dbContext.SaveChangesAsync(ct);
        }

        return new BootstrapSeedResult(
            permsInserted,
            rolesCreated,
            rpAdded,
            SuperAdminCreated: true,
            Message: $"Bootstrapped initial super-admin '{adminUser.NormalizedEmail}' with role 'ADMIN'.");
    }
}
