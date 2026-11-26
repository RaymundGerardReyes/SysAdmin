using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Identity.ExternalAuth;
using EduQuest.Domain.Identity.Users;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Identity;

public sealed class ApplicationUserRepository(EduQuestDbContext dbContext) : IApplicationUserRepository
{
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

    public Task AddAsync(ApplicationUser user, CancellationToken ct) =>
        dbContext.ApplicationUsers.AddAsync(user, ct).AsTask();
}
