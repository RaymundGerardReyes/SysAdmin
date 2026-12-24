using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Identity.ExternalAuth;
using EduQuest.Domain.Identity.Users;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Identity;

public sealed partial class ApplicationUserRepository(EduQuestDbContext dbContext) : IApplicationUserRepository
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

    public async Task<UserBusinessId> NextBusinessIdAsync(CancellationToken ct)
    {
        var seq = await dbContext.Database
            .SqlQueryRaw<long>("SELECT nextval('identity.user_business_id_seq') AS \"Value\"")
            .SingleAsync(ct);
        return UserBusinessId.FromSequence(seq);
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
}
