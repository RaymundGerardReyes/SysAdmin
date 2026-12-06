using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Access.Credentials;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Access;

public sealed partial class CredentialReleaseRepository(EduQuestDbContext dbContext) : ICredentialReleaseRepository
{
    public Task<CredentialRelease?> GetByIdAsync(Guid releaseId, CancellationToken ct) =>
        dbContext.CredentialReleases.FirstOrDefaultAsync(r => r.Id == releaseId, ct);

    public Task<CredentialRelease?> GetByIdNoTrackingAsync(Guid releaseId, CancellationToken ct) =>
        dbContext.CredentialReleases.AsNoTracking().FirstOrDefaultAsync(r => r.Id == releaseId, ct);

    public Task AddAsync(CredentialRelease release, CancellationToken ct) =>
        dbContext.CredentialReleases.AddAsync(release, ct).AsTask();

    public async Task<bool> TryClaimForRedemptionAsync(
        Guid releaseId,
        Guid recipientEmployeeId,
        string actorId,
        DateTimeOffset utcNow,
        CancellationToken ct)
    {
        var updated = await dbContext.CredentialReleases
            .Where(r =>
                r.Id == releaseId &&
                r.RecipientEmployeeId == recipientEmployeeId &&
                r.ConsumedAtUtc == null &&
                r.RevokedAtUtc == null &&
                r.ExpiresAtUtc > utcNow)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(r => r.ConsumedAtUtc, utcNow)
                .SetProperty(r => r.ConsumedByActorId, actorId)
                .SetProperty(r => r.UpdatedAtUtc, utcNow)
                .SetProperty(r => r.UpdatedByActorId, actorId)
                .SetProperty(r => r.RowVersion, r => r.RowVersion + 1),
                ct);

        return updated == 1;
    }

    public async Task<int> RevokePendingByAssignmentAsync(
        Guid assignmentId,
        string reason,
        string actorId,
        DateTimeOffset utcNow,
        CancellationToken ct)
    {
        var pending = await dbContext.CredentialReleases
            .Where(r =>
                r.AccessAssignmentId == assignmentId &&
                r.ConsumedAtUtc == null &&
                r.RevokedAtUtc == null)
            .ToListAsync(ct);

        foreach (var release in pending)
        {
            release.Revoke(reason, actorId, utcNow);
        }

        return pending.Count;
    }

    public async Task<int> RevokePendingByServiceAccountAsync(
        Guid serviceAccountId,
        string? excludeVaultRefUri,
        string reason,
        string actorId,
        DateTimeOffset utcNow,
        CancellationToken ct)
    {
        var pending = await dbContext.CredentialReleases
            .Where(r =>
                r.ServiceAccountId == serviceAccountId &&
                r.ConsumedAtUtc == null &&
                r.RevokedAtUtc == null)
            .ToListAsync(ct);

        var revokedCount = 0;
        foreach (var release in pending)
        {
            if (!string.IsNullOrWhiteSpace(excludeVaultRefUri) &&
                string.Equals(
                    release.CredentialVaultReferenceSnapshot.ReferenceUri,
                    excludeVaultRefUri,
                    StringComparison.Ordinal))
            {
                continue;
            }

            release.Revoke(reason, actorId, utcNow);
            revokedCount++;
        }

        return revokedCount;
    }

    public Task<bool> UserHasPermissionAsync(Guid applicationUserId, string permissionCode, CancellationToken ct) =>
        (from ur in dbContext.UserRoles.AsNoTracking()
         join rp in dbContext.RolePermissions.AsNoTracking() on ur.RoleId equals rp.RoleId
         join p in dbContext.Permissions.AsNoTracking() on rp.PermissionId equals p.Id
         where ur.ApplicationUserId == applicationUserId && (p.Code == permissionCode || p.Code == "*")
         select p.Id).AnyAsync(ct);
}
