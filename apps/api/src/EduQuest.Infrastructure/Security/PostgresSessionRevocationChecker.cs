using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Identity.ExternalAuth;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Security;

public sealed class PostgresSessionRevocationChecker(
    EduQuestDbContext dbContext,
    TimeProvider timeProvider)
    : ISessionRevocationChecker
{
    public async Task<SessionRevocationCheckResult> CheckAsync(
        string actorId,
        Guid? sessionId,
        CancellationToken ct)
    {
        if (sessionId is null)
        {
            return SessionRevocationCheckResult.Revoked(
                "SESSION_ID_MISSING",
                "An active EduQuest session identifier is required.");
        }

        var utcNow = timeProvider.GetUtcNow();

        var record = await (
            from s in dbContext.ApplicationSessions.AsNoTracking()
            join u in dbContext.ApplicationUsers.AsNoTracking() on s.ApplicationUserId equals u.Id
            where s.Id == sessionId.Value
            select new
            {
                u.Id,
                BusinessId = u.BusinessId.Value,
                u.NormalizedEmail,
                u.Status,
                u.RegistryDesiredStatus,
                u.EmploymentStanding,
                s.ExpiresAtUtc,
                s.RevokedAtUtc
            }).FirstOrDefaultAsync(ct);

        if (record is null)
        {
            return SessionRevocationCheckResult.Revoked("SESSION_NOT_FOUND", "Session does not exist.");
        }

        // Prevent cross-user session header replay: session owner must match authenticated edge actor.
        var actorMatches =
            string.Equals(actorId, record.Id.ToString(), StringComparison.OrdinalIgnoreCase) ||
            string.Equals(actorId, record.BusinessId, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(actorId, record.NormalizedEmail, StringComparison.OrdinalIgnoreCase);

        if (!actorMatches)
        {
            return SessionRevocationCheckResult.Revoked("SESSION_ACTOR_MISMATCH", "Session does not belong to the authenticated actor.");
        }

        var eligibility = EffectiveLoginEligibilityPolicy.Evaluate(
            record.Status,
            record.RegistryDesiredStatus,
            record.EmploymentStanding);

        if (!eligibility.IsEligible)
        {
            return SessionRevocationCheckResult.Revoked(eligibility.DenialCode!, eligibility.DenialMessage!);
        }

        if (record.RevokedAtUtc is not null)
        {
            return SessionRevocationCheckResult.Revoked("SESSION_REVOKED", "This session has been revoked.");
        }

        if (record.ExpiresAtUtc <= utcNow)
        {
            return SessionRevocationCheckResult.Revoked("SESSION_EXPIRED", "This session has expired.");
        }

        var dbRoles = await (
            from ur in dbContext.UserRoles.AsNoTracking()
            join r in dbContext.Roles.AsNoTracking() on ur.RoleId equals r.Id
            where ur.ApplicationUserId == record.Id
            select r.Code)
            .Distinct()
            .ToArrayAsync(ct);

        var dbPermissions = await (
            from ur in dbContext.UserRoles.AsNoTracking()
            join rp in dbContext.RolePermissions.AsNoTracking() on ur.RoleId equals rp.RoleId
            join p in dbContext.Permissions.AsNoTracking() on rp.PermissionId equals p.Id
            where ur.ApplicationUserId == record.Id
            select p.Code)
            .Distinct()
            .ToArrayAsync(ct);

        return SessionRevocationCheckResult.Active(dbRoles, dbPermissions);
    }

    public Task<string?> ResolveActorIdForDevelopmentSessionAsync(Guid sessionId, CancellationToken ct) =>
        (from s in dbContext.ApplicationSessions.AsNoTracking()
         join u in dbContext.ApplicationUsers.AsNoTracking() on s.ApplicationUserId equals u.Id
         where s.Id == sessionId
         select u.NormalizedEmail).FirstOrDefaultAsync(ct);
}
