using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Identity.Users;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Identity;

public sealed partial class ApplicationUserRepository
{
    public async Task<CursorPage<ApplicationUserSummaryDto>> ListAsync(
        ApplicationUserStatus? status,
        string? search,
        string? cursor,
        int pageSize,
        CancellationToken ct)
    {
        var bounded = Math.Clamp(pageSize, 1, 100);
        var query = dbContext.ApplicationUsers
            .AsNoTracking()
            .Include(u => u.GoogleIdentity)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(u => u.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(u =>
                u.NormalizedEmail.Contains(term)
                || u.DisplayName.ToLower().Contains(term));
        }

        if (Guid.TryParse(cursor, out var cursorId))
        {
            query = query.Where(u => u.Id.CompareTo(cursorId) > 0);
        }

        var rows = await query
            .OrderBy(u => u.Id)
            .Take(bounded + 1)
            .Select(u => new ApplicationUserSummaryDto(
                u.Id,
                u.BusinessId.Value,
                u.NormalizedEmail,
                u.DisplayName,
                u.Status.ToString(),
                u.RegistryDesiredStatus.ToString(),
                u.EmploymentStanding.ToString(),
                u.LinkedEmployeeId,
                u.GoogleIdentity != null,
                u.RowVersion))
            .ToListAsync(ct);

        var hasMore = rows.Count > bounded;
        var items = hasMore ? rows.Take(bounded).ToArray() : rows.ToArray();
        var nextCursor = hasMore ? items[^1].Id.ToString() : null;
        return new CursorPage<ApplicationUserSummaryDto>(items, nextCursor, hasMore);
    }

    public async Task<ApplicationUserDetailDto?> GetDetailByIdAsync(Guid userId, CancellationToken ct)
    {
        var user = await dbContext.ApplicationUsers
            .AsNoTracking()
            .Include(u => u.GoogleIdentity)
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

        if (user is null)
        {
            return null;
        }

        var roles = await (
            from ur in dbContext.UserRoles.AsNoTracking()
            join r in dbContext.Roles.AsNoTracking() on ur.RoleId equals r.Id
            where ur.ApplicationUserId == user.Id
            select r.Code).Distinct().OrderBy(c => c).ToArrayAsync(ct);

        return new ApplicationUserDetailDto(
            user.Id,
            user.BusinessId.Value,
            user.NormalizedEmail,
            user.DisplayName,
            user.Status.ToString(),
            user.RegistryDesiredStatus.ToString(),
            user.EmploymentStanding.ToString(),
            user.LinkedEmployeeId,
            user.CredentialVaultRef?.ReferenceUri,
            user.GoogleIdentity is not null,
            roles,
            user.RowVersion,
            user.CreatedAtUtc,
            user.UpdatedAtUtc);
    }

    public async Task<IReadOnlyList<UserSessionSummaryDto>> ListSessionsAsync(
        Guid userId,
        bool activeOnly,
        DateTimeOffset utcNow,
        CancellationToken ct)
    {
        var query = dbContext.ApplicationSessions
            .AsNoTracking()
            .Where(s => s.ApplicationUserId == userId);

        if (activeOnly)
        {
            query = query.Where(s => s.RevokedAtUtc == null && s.ExpiresAtUtc > utcNow);
        }

        return await query
            .OrderByDescending(s => s.IssuedAtUtc)
            .Take(100)
            .Select(s => new UserSessionSummaryDto(
                s.Id,
                s.ApplicationUserId,
                s.ClientIpAddress,
                s.UserAgent,
                s.IssuedAtUtc,
                s.ExpiresAtUtc,
                s.RevokedAtUtc,
                s.RevocationReason,
                s.RevokedAtUtc == null && s.ExpiresAtUtc > utcNow))
            .ToArrayAsync(ct);
    }

    public async Task<bool> RevokeSessionDirectlyAsync(
        Guid sessionId,
        string reason,
        string actorId,
        DateTimeOffset utcNow,
        CancellationToken ct)
    {
        var affected = await dbContext.ApplicationSessions
            .Where(s => s.Id == sessionId && s.RevokedAtUtc == null && s.ExpiresAtUtc > utcNow)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(s => s.RevokedAtUtc, utcNow)
                    .SetProperty(s => s.RevocationReason, reason)
                    .SetProperty(s => s.RevokedByActorId, actorId),
                ct);

        return affected == 1;
    }

    public Task AddAsync(ApplicationUser user, CancellationToken ct) =>
        dbContext.ApplicationUsers.AddAsync(user, ct).AsTask();
}
