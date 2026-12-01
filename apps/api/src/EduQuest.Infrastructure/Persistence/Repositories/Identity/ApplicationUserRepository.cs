using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Identity.ExternalAuth;
using EduQuest.Domain.Identity.Users;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Identity;

public sealed class ApplicationUserRepository(EduQuestDbContext dbContext) : IApplicationUserRepository
{
    public Task<ApplicationUser?> GetByIdAsync(Guid userId, CancellationToken ct) =>
        dbContext.ApplicationUsers.FirstOrDefaultAsync(u => u.Id == userId, ct);

    public async Task<Guid?> ResolveActorUserIdAsync(string actorId, Guid? sessionId, CancellationToken ct)
    {
        if (sessionId.HasValue)
        {
            var fromSession = await dbContext.ApplicationSessions
                .AsNoTracking()
                .Where(s => s.Id == sessionId.Value)
                .Select(s => (Guid?)s.ApplicationUserId)
                .FirstOrDefaultAsync(ct);

            if (fromSession.HasValue)
            {
                return fromSession;
            }
        }

        if (Guid.TryParse(actorId, out var parsedId))
        {
            var exists = await dbContext.ApplicationUsers
                .AsNoTracking()
                .AnyAsync(u => u.Id == parsedId, ct);
            if (exists)
            {
                return parsedId;
            }
        }

        if (string.IsNullOrWhiteSpace(actorId))
        {
            return null;
        }

        var normalized = actorId.Trim().ToLowerInvariant();
        return await dbContext.ApplicationUsers
            .AsNoTracking()
            .Where(u => u.NormalizedEmail == normalized)
            .Select(u => (Guid?)u.Id)
            .FirstOrDefaultAsync(ct);
    }

    public Task<ApplicationUser?> GetByIdWithAuthAndSessionsAsync(Guid userId, CancellationToken ct) =>
        dbContext.ApplicationUsers
            .Include(u => u.GoogleIdentity)
            .Include(u => u.Sessions)
            .FirstOrDefaultAsync(u => u.Id == userId, ct);

    public Task<ApplicationUser?> GetByNormalizedEmailWithAuthAsync(string normalizedEmail, CancellationToken ct) =>
        dbContext.ApplicationUsers
            .Include(u => u.GoogleIdentity)
            .Include(u => u.Sessions)
            .FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, ct);

    public Task<ApplicationUser?> GetByGoogleSubjectWithAuthAsync(GoogleSubjectId subjectId, CancellationToken ct) =>
        dbContext.ApplicationUsers
            .Include(u => u.GoogleIdentity)
            .Include(u => u.Sessions)
            .FirstOrDefaultAsync(u => u.GoogleIdentity != null && u.GoogleIdentity.SubjectId == subjectId, ct);

    public Task<bool> IsGoogleSubjectBoundToAnotherUserAsync(
        GoogleSubjectId subjectId,
        Guid excludedUserId,
        CancellationToken ct) =>
        dbContext.ExternalIdentities
            .AsNoTracking()
            .AnyAsync(e => e.SubjectId == subjectId && e.ApplicationUserId != excludedUserId, ct);

    public async Task<CurrentSessionDetails?> GetActiveSessionDetailsAsync(
        Guid sessionId,
        DateTimeOffset utcNow,
        CancellationToken ct)
    {
        var sessionRow = await (
            from s in dbContext.ApplicationSessions.AsNoTracking()
            join u in dbContext.ApplicationUsers.AsNoTracking() on s.ApplicationUserId equals u.Id
            where s.Id == sessionId && s.RevokedAtUtc == null && s.ExpiresAtUtc > utcNow
            select new
            {
                s.Id,
                UserId = u.Id,
                BusinessId = u.BusinessId.Value,
                u.NormalizedEmail,
                u.DisplayName,
                u.Status,
                s.IssuedAtUtc,
                s.ExpiresAtUtc
            }).FirstOrDefaultAsync(ct);

        if (sessionRow is null)
        {
            return null;
        }

        var roles = await (
            from ur in dbContext.UserRoles.AsNoTracking()
            join r in dbContext.Roles.AsNoTracking() on ur.RoleId equals r.Id
            where ur.ApplicationUserId == sessionRow.UserId
            select r.Code).Distinct().ToArrayAsync(ct);

        var permissions = await (
            from ur in dbContext.UserRoles.AsNoTracking()
            join rp in dbContext.RolePermissions.AsNoTracking() on ur.RoleId equals rp.RoleId
            join p in dbContext.Permissions.AsNoTracking() on rp.PermissionId equals p.Id
            where ur.ApplicationUserId == sessionRow.UserId
            select p.Code).Distinct().ToArrayAsync(ct);

        return new CurrentSessionDetails(
            SessionId: sessionRow.Id,
            UserId: sessionRow.UserId,
            UserBusinessId: sessionRow.BusinessId,
            Email: sessionRow.NormalizedEmail,
            DisplayName: sessionRow.DisplayName,
            UserStatus: sessionRow.Status.ToString(),
            IssuedAtUtc: sessionRow.IssuedAtUtc,
            ExpiresAtUtc: sessionRow.ExpiresAtUtc,
            Roles: roles,
            Permissions: permissions);
    }

    public Task<bool> ExistsByBusinessIdAsync(UserBusinessId businessId, CancellationToken ct) =>
        dbContext.ApplicationUsers.AsNoTracking().AnyAsync(u => u.BusinessId == businessId, ct);

    public Task<bool> ExistsByNormalizedEmailAsync(string normalizedEmail, Guid? excludeUserId, CancellationToken ct) =>
        dbContext.ApplicationUsers
            .AsNoTracking()
            .AnyAsync(
                u => u.NormalizedEmail == normalizedEmail
                     && (!excludeUserId.HasValue || u.Id != excludeUserId.Value),
                ct);

    public Task<bool> ExistsByLinkedEmployeeIdAsync(Guid employeeId, Guid? excludeUserId, CancellationToken ct) =>
        dbContext.ApplicationUsers
            .AsNoTracking()
            .AnyAsync(
                u => u.LinkedEmployeeId == employeeId
                     && (!excludeUserId.HasValue || u.Id != excludeUserId.Value),
                ct);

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
