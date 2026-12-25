using System.Text;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Governance.Audit;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Governance;

public sealed class AuditRepository(EduQuestDbContext dbContext) : IAuditRepository
{
    public async Task<CursorPage<AuditEventSummaryDto>> SearchAsync(
        AuditEventSearchFilter filter,
        CancellationToken ct)
    {
        var query = dbContext.AuditEvents
            .AsNoTracking()
            .Include(e => e.Changes)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.CommandName))
            query = query.Where(e => e.CommandName == filter.CommandName);
        if (!string.IsNullOrWhiteSpace(filter.ActorId))
            query = query.Where(e => e.ActorId == filter.ActorId);
        if (!string.IsNullOrWhiteSpace(filter.TargetEntityType))
            query = query.Where(e => e.TargetEntityType == filter.TargetEntityType);
        if (!string.IsNullOrWhiteSpace(filter.TargetEntityId))
            query = query.Where(e => e.TargetEntityId == filter.TargetEntityId);
        if (filter.ResultStatus.HasValue)
            query = query.Where(e => e.ResultStatus == filter.ResultStatus.Value);
        if (filter.FromUtc.HasValue)
            query = query.Where(e => e.OccurredAtUtc >= filter.FromUtc.Value);
        if (filter.ToUtc.HasValue)
            query = query.Where(e => e.OccurredAtUtc <= filter.ToUtc.Value);

        if (TryDecodeCursor(filter.Cursor, out var cursorTime, out var cursorId))
        {
            query = query.Where(e =>
                e.OccurredAtUtc < cursorTime ||
                (e.OccurredAtUtc == cursorTime && e.Id.CompareTo(cursorId) < 0));
        }

        var rows = await query
            .OrderByDescending(e => e.OccurredAtUtc)
            .ThenByDescending(e => e.Id)
            .Take(filter.Limit + 1)
            .ToListAsync(ct);

        var hasMore = rows.Count > filter.Limit;
        var pageItems = hasMore ? rows.Take(filter.Limit).ToList() : rows;

        string? nextCursor = hasMore && pageItems.Count > 0
            ? EncodeCursor(pageItems[^1].OccurredAtUtc, pageItems[^1].Id)
            : null;

        var dtos = pageItems.Select(e => new AuditEventSummaryDto(
            e.Id,
            e.CommandName,
            e.ActionType.ToString(),
            e.ActorType.ToString(),
            e.ActorId,
            e.ResultStatus.ToString(),
            e.CorrelationId,
            e.ClientIpAddress,
            e.TargetEntityType,
            e.TargetEntityId,
            e.AuditReason,
            e.ErrorCode,
            e.OccurredAtUtc,
            e.Changes.Select(c => new AuditChangeDto(
                c.EntityType, c.EntityId, c.FieldName, c.OldValueJson, c.NewValueJson)).ToArray()))
            .ToArray();

        return new CursorPage<AuditEventSummaryDto>(dtos, nextCursor, hasMore);
    }

    public async Task<AuditEventDetailDto?> GetByIdWithChangesAsync(Guid auditEventId, CancellationToken ct)
    {
        var ev = await dbContext.AuditEvents
            .AsNoTracking()
            .Include(e => e.Changes)
            .FirstOrDefaultAsync(e => e.Id == auditEventId, ct);

        if (ev is null)
            return null;

        return new AuditEventDetailDto(
            ev.Id,
            ev.CommandName,
            ev.ActionType.ToString(),
            ev.ActorType.ToString(),
            ev.ActorId,
            ev.ResultStatus.ToString(),
            ev.CorrelationId,
            ev.IdempotencyKey,
            ev.ClientIpAddress,
            ev.TargetEntityType,
            ev.TargetEntityId,
            ev.AuditReason,
            ev.ErrorCode,
            ev.ErrorMessage,
            ev.OccurredAtUtc,
            ev.Changes.Select(c => new AuditChangeDto(
                c.EntityType, c.EntityId, c.FieldName, c.OldValueJson, c.NewValueJson)).ToArray());
    }

    public Task<int> CountSuccessfulCommandEventsAsync(
        string commandName,
        string targetEntityId,
        CancellationToken ct) =>
        dbContext.AuditEvents.AsNoTracking().CountAsync(
            e => e.CommandName == commandName
                && e.TargetEntityId == targetEntityId
                && e.ResultStatus == AuditResultStatus.Succeeded,
            ct);

    private static string EncodeCursor(DateTimeOffset occurredAtUtc, Guid id)
    {
        var raw = $"{occurredAtUtc.UtcTicks}|{id:N}";
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(raw))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private static bool TryDecodeCursor(string? cursor, out DateTimeOffset occurredAtUtc, out Guid id)
    {
        occurredAtUtc = default;
        id = default;

        if (string.IsNullOrWhiteSpace(cursor))
            return false;

        try
        {
            var padded = cursor.Replace('-', '+').Replace('_', '/');
            padded = (padded.Length % 4) switch { 2 => padded + "==", 3 => padded + "=", _ => padded };
            var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(padded));
            var parts = decoded.Split('|');
            if (parts.Length == 2 && long.TryParse(parts[0], out var ticks) && Guid.TryParse(parts[1], out id))
            {
                occurredAtUtc = new DateTimeOffset(ticks, TimeSpan.Zero);
                return true;
            }
        }
        catch
        {
        }

        return false;
    }
}
