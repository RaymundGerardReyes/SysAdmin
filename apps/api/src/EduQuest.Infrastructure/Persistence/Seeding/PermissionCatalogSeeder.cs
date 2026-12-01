using EduQuest.Application.Security;
using EduQuest.Domain.Identity.AccessControl;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Seeding;

/// <summary>
/// Idempotently seeds identity.permissions from PermissionCatalog without altering existing role assignments.
/// Invoke via `--seed-permissions` CLI flag or integration test fixture setup.
/// </summary>
public sealed class PermissionCatalogSeeder(EduQuestDbContext dbContext)
{
    public async Task<int> SeedAsync(CancellationToken ct = default)
    {
        var existingCodes = await dbContext.Permissions
            .AsNoTracking()
            .Select(p => p.Code)
            .ToHashSetAsync(StringComparer.Ordinal, ct);

        var inserted = 0;

        foreach (var def in PermissionCatalog.All)
        {
            if (existingCodes.Contains(def.Code))
            {
                continue;
            }

            dbContext.Permissions.Add(Permission.Create(def.Code, def.Module, def.Description));
            existingCodes.Add(def.Code);
            inserted++;
        }

        if (inserted > 0)
        {
            await dbContext.SaveChangesAsync(ct);
        }

        return inserted;
    }
}
