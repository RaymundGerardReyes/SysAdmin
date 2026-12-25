using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Domain.Integrations.GoogleChat;
using EduQuest.Domain.Reporting.CrmDistribution;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Reporting;

public sealed class CrmDistributionRepository(EduQuestDbContext dbContext) : ICrmDistributionRepository
{
    public async Task<string> NextScheduleBusinessIdAsync(CancellationToken ct)
    {
        var next = await NextSequenceValueAsync("reporting.crm_schedule_business_id_seq", ct);
        return CrmAutoSendSchedule.FormatBusinessId(next);
    }

    public async Task<string> NextDeliveryBusinessIdAsync(CancellationToken ct)
    {
        var next = await NextSequenceValueAsync("reporting.crm_delivery_business_id_seq", ct);
        return CrmReportDelivery.FormatBusinessId(next);
    }

    public async Task AddScheduleAsync(CrmAutoSendSchedule schedule, CancellationToken ct) =>
        await dbContext.CrmAutoSendSchedules.AddAsync(schedule, ct);

    public Task<CrmAutoSendSchedule?> GetScheduleByIdAsync(Guid id, CancellationToken ct) =>
        dbContext.CrmAutoSendSchedules.FirstOrDefaultAsync(s => s.Id == id, ct);

    public async Task<IReadOnlyList<CrmAutoSendSchedule>> ListSchedulesAsync(int limit, CancellationToken ct) =>
        await dbContext.CrmAutoSendSchedules
            .AsNoTracking()
            .OrderByDescending(s => s.CreatedAtUtc)
            .Take(limit)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<CrmAutoSendSchedule>> ClaimDueSchedulesAsync(
        DateTimeOffset utcNow,
        int batchSize,
        CancellationToken ct) =>
        await dbContext.CrmAutoSendSchedules
            .Where(s => s.Status == CrmScheduleStatus.Active && s.NextRunAtUtc != null && s.NextRunAtUtc <= utcNow)
            .OrderBy(s => s.NextRunAtUtc)
            .Take(batchSize)
            .ToListAsync(ct);

    public async Task AddDeliveryAsync(CrmReportDelivery delivery, CancellationToken ct) =>
        await dbContext.CrmReportDeliveries.AddAsync(delivery, ct);

    public Task<CrmReportDelivery?> GetDeliveryByIdAsync(Guid id, CancellationToken ct) =>
        dbContext.CrmReportDeliveries
            .Include(d => d.ViewerGrants)
            .FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task<IReadOnlyList<CrmReportDelivery>> ListDeliveriesAsync(int limit, CancellationToken ct) =>
        await dbContext.CrmReportDeliveries
            .AsNoTracking()
            .Include(d => d.ViewerGrants)
            .OrderByDescending(d => d.CreatedAtUtc)
            .Take(limit)
            .ToListAsync(ct);

    public async Task<(Guid UserId, string DisplayName, string NormalizedEmail, bool IsSuperAdmin)?> ResolveCurrentUserAsync(
        string actorId,
        Guid? sessionId,
        CancellationToken ct)
    {
        Domain.Identity.Users.ApplicationUser? user = null;
        if (sessionId.HasValue)
        {
            var userId = await dbContext.ApplicationSessions
                .AsNoTracking()
                .Where(s => s.Id == sessionId.Value && s.RevokedAtUtc == null)
                .Select(s => (Guid?)s.ApplicationUserId)
                .FirstOrDefaultAsync(ct);
            if (userId.HasValue)
                user = await dbContext.ApplicationUsers.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId.Value, ct);
        }

        if (user is null && Guid.TryParse(actorId, out var parsedId))
            user = await dbContext.ApplicationUsers.AsNoTracking().FirstOrDefaultAsync(u => u.Id == parsedId, ct);

        if (user is null && !string.IsNullOrWhiteSpace(actorId))
        {
            var norm = actorId.Trim().ToLowerInvariant();
            user = await dbContext.ApplicationUsers.AsNoTracking().FirstOrDefaultAsync(u => u.NormalizedEmail == norm, ct);
        }

        if (user is null) return null;

        var isSuperAdmin = await (
            from ur in dbContext.UserRoles.AsNoTracking()
            join rp in dbContext.RolePermissions.AsNoTracking() on ur.RoleId equals rp.RoleId
            join p in dbContext.Permissions.AsNoTracking() on rp.PermissionId equals p.Id
            where ur.ApplicationUserId == user.Id && p.Code == "*"
            select p.Id).AnyAsync(ct);

        return (user.Id, user.DisplayName, user.NormalizedEmail, isSuperAdmin);
    }

    public async Task<IReadOnlyDictionary<Guid, (bool Connected, string Status)>> GetOwnerChatStatusesAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken ct)
    {
        if (userIds.Count == 0) return new Dictionary<Guid, (bool, string)>();
        var rows = await dbContext.GoogleChatConnections
            .AsNoTracking()
            .Where(c => userIds.Contains(c.ApplicationUserId))
            .Select(c => new { c.ApplicationUserId, c.Status })
            .ToListAsync(ct);

        return rows.ToDictionary(
            r => r.ApplicationUserId,
            r => (r.Status == GoogleChatConnectionStatus.Connected, r.Status.ToString()));
    }

    public Task SaveChangesAsync(CancellationToken ct) => dbContext.SaveChangesAsync(ct);

    private async Task<long> NextSequenceValueAsync(string sequenceName, CancellationToken ct)
    {
        var conn = dbContext.Database.GetDbConnection();
        var shouldClose = conn.State != System.Data.ConnectionState.Open;
        if (shouldClose) await conn.OpenAsync(ct);
        try
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = $"SELECT nextval('{sequenceName}')";
            var val = await cmd.ExecuteScalarAsync(ct);
            return Convert.ToInt64(val);
        }
        finally
        {
            if (shouldClose) await conn.CloseAsync();
        }
    }
}
