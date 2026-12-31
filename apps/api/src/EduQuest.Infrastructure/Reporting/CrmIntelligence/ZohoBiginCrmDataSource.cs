using System.Globalization;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.ZohoBigin;
using EduQuest.Domain.Reporting.CrmDistribution;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Reporting.CrmIntelligence;

/// <summary>
/// Pure PostgreSQL read-only adapter that projects synced Zoho Bigin snapshots and the
/// 9-column reconstructed audit ledger into CrmTabularSheet payloads (zero HTTP I/O inside DB locks).
/// </summary>
public sealed class ZohoBiginCrmDataSource(EduQuestDbContext dbContext) : IZohoBiginCrmDataSource
{
    public async Task<Result<ZohoBiginTabularSheetData>> BuildTasksSheetAsync(CancellationToken ct)
    {
        var conn = await dbContext.ZohoBiginConnections.AsNoTracking()
            .FirstOrDefaultAsync(c => c.ConnectionKey == ZohoBiginConnection.SingletonKey, ct);
        if (conn is null || conn.Status == ZohoBiginConnectionStatus.Disconnected)
            return Error.Validation("ZBIGIN_NOT_CONNECTED", "Connect Zoho Bigin API Gateway and run a sync before analyzing live Tasks.");

        var tasks = await dbContext.ZohoBiginActivitySnapshots.AsNoTracking()
            .Where(s => s.Module == "Tasks" && !s.IsDeleted)
            .OrderBy(s => s.DueDate)
            .ThenBy(s => s.OwnerName)
            .ToListAsync(ct);

        if (tasks.Count == 0)
            return Error.Validation("ZBIGIN_NO_CACHED_TASKS", "No active Zoho Bigin Tasks are cached yet. Click 'Sync Now' to pull live Tasks.");

        var rows = new List<IReadOnlyList<string>>(tasks.Count + 1)
        {
            new[]
            {
                "Task Id", "Task Owner", "Subject", "Due Date", "Status",
                "Related To", "Contact Name", "Description", "Priority", "Reminder", "Repeat", "Tag"
            }
        };

        foreach (var t in tasks)
        {
            rows.Add(new[]
            {
                t.BiginRecordId,
                t.OwnerName ?? string.Empty,
                t.Subject,
                t.DueDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty,
                t.Status ?? string.Empty,
                !string.IsNullOrWhiteSpace(t.RelatedName) ? t.RelatedName : (t.AccountName ?? string.Empty),
                t.ContactName ?? string.Empty,
                t.Description ?? string.Empty,
                t.Priority ?? string.Empty,
                t.ReminderSummary ?? string.Empty,
                t.RepeatSummary ?? string.Empty,
                t.TagsCsv ?? string.Empty
            });
        }

        var syncedLabel = conn.LastActivitySyncAtUtc.HasValue
            ? conn.LastActivitySyncAtUtc.Value.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture)
            : "unsynced";
        return new ZohoBiginTabularSheetData($"Zoho Bigin Live API ({conn.OrgName ?? conn.DataCenter.ToString()} · {syncedLabel})", rows);
    }

    public async Task<Result<ZohoBiginTabularSheetData>> BuildAuditSheetAsync(
        DateOnly activityStart,
        DateOnly activityEnd,
        CancellationToken ct)
    {
        var conn = await dbContext.ZohoBiginConnections.AsNoTracking()
            .FirstOrDefaultAsync(c => c.ConnectionKey == ZohoBiginConnection.SingletonKey, ct);
        if (conn is null || conn.Status == ZohoBiginConnectionStatus.Disconnected)
            return Error.Validation("ZBIGIN_NOT_CONNECTED", "Connect Zoho Bigin API Gateway and run a sync before analyzing live Activity Logs.");

        var fromUtc = new DateTimeOffset(activityStart.AddDays(-30).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var toUtc = new DateTimeOffset(activityEnd.AddDays(2).ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero);

        var events = await dbContext.ZohoBiginAuditEvents.AsNoTracking()
            .Where(e => e.AuditedAtUtc >= fromUtc && e.AuditedAtUtc <= toUtc)
            .OrderByDescending(e => e.AuditedAtUtc)
            .Take(200_000)
            .ToListAsync(ct);

        if (events.Count == 0)
            return Error.Validation("ZBIGIN_NO_AUDIT_EVENTS", "No reconstructed Zoho Bigin audit events exist in this date window yet. Click 'Sync Now' to populate the ledger.");

        var rows = new List<IReadOnlyList<string>>(events.Count + 1)
        {
            new[]
            {
                "Done By", "Action", "Module", "Record Name", "Related Module",
                "Related Name", "Account Name", "Audited Time", "Pipeline"
            }
        };

        foreach (var e in events)
        {
            rows.Add(new[]
            {
                e.DoneBy, e.Action, e.Module, e.RecordName, e.RelatedModule,
                e.RelatedName, e.AccountName, e.AuditedTimeLocal, e.Pipeline
            });
        }

        var syncedLabel = conn.LastActivitySyncAtUtc.HasValue
            ? conn.LastActivitySyncAtUtc.Value.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture)
            : "unsynced";
        return new ZohoBiginTabularSheetData($"Zoho Bigin GET-Only Audit Ledger ({conn.OrgName ?? conn.DataCenter.ToString()} · {syncedLabel})", rows);
    }

    public async Task<Result<ZohoBiginTabularSheetData?>> BuildScheduleSheetAsync(
        DateOnly planningStart,
        DateOnly planningEnd,
        CancellationToken ct)
    {
        var conn = await dbContext.ZohoBiginConnections.AsNoTracking()
            .FirstOrDefaultAsync(c => c.ConnectionKey == ZohoBiginConnection.SingletonKey, ct);
        if (conn is null || conn.Status == ZohoBiginConnectionStatus.Disconnected)
            return (ZohoBiginTabularSheetData?)null;

        var tz = CrmScheduleTimeCalculator.ResolveTimeZone(conn.OrgTimeZone);
        var items = await dbContext.ZohoBiginActivitySnapshots.AsNoTracking()
            .Where(s => !s.IsDeleted && (s.Module == "Tasks" || s.Module == "Events" || s.Module == "Calls"))
            .ToListAsync(ct);

        if (items.Count == 0) return (ZohoBiginTabularSheetData?)null;

        var rows = new List<IReadOnlyList<string>>(items.Count + 1)
        {
            new[] { "Record ID", "Owner", "Activity Type", "Subject", "Scheduled Start", "Status", "Related To" }
        };

        foreach (var s in items)
        {
            string scheduled = string.Empty;
            if (s.ScheduledStartUtc.HasValue)
            {
                var local = TimeZoneInfo.ConvertTime(s.ScheduledStartUtc.Value, tz).DateTime;
                scheduled = local.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            }
            else if (s.DueDate.HasValue)
            {
                scheduled = s.DueDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }

            var kind = s.Module switch
            {
                "Events" => "Meeting",
                "Calls" => "Call",
                _ => "Task"
            };
            var status = !string.IsNullOrWhiteSpace(s.Status) ? s.Status : (s.Module == "Events" ? "Scheduled" : "Open");

            rows.Add(new[]
            {
                s.BiginRecordId,
                s.OwnerName ?? string.Empty,
                kind,
                s.Subject,
                scheduled,
                status,
                !string.IsNullOrWhiteSpace(s.RelatedName) ? s.RelatedName : (s.AccountName ?? string.Empty)
            });
        }

        return new ZohoBiginTabularSheetData($"Zoho Bigin Live Schedule ({conn.OrgName ?? conn.DataCenter.ToString()})", rows);
    }
}
