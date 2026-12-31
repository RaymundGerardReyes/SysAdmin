using System.Diagnostics;
using System.Text.Json;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.ZohoBigin;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.ZohoBigin;

/// <summary>
/// Executes the 6-step strictly HTTP GET-only Zoho Bigin sync pipeline outside long DB transactions:
/// 1) Metadata/Users  2) Parent Caches (Pipelines, Contacts, Accounts)
/// 3) Active Tasks/Events/Calls/(Notes)  4) /deleted?type=all ledgers
/// 5) Local 3-branch join + diff persistence  6) Periodic /actions/count reconciliation.
/// </summary>
public sealed class ZohoBiginSyncOrchestrator(
    EduQuestDbContext dbContext,
    ZohoBiginApiClient apiClient,
    ZohoBiginTokenManager tokenManager,
    IOptions<ZohoBiginOptions> options,
    TimeProvider timeProvider,
    ILogger<ZohoBiginSyncOrchestrator> logger)
    : IZohoBiginSyncOrchestrator
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly SemaphoreSlim SyncGate = new(1, 1);

    private readonly ZohoBiginOptions _options = options.Value;

    public async Task EnsureFreshForScheduledReportAsync(TimeSpan maxAge, CancellationToken ct)
    {
        if (!_options.Enabled) return;
        var conn = await dbContext.ZohoBiginConnections.AsNoTracking()
            .FirstOrDefaultAsync(c => c.ConnectionKey == ZohoBiginConnection.SingletonKey, ct);
        if (conn is null || conn.Status != ZohoBiginConnectionStatus.Connected) return;

        var utcNow = timeProvider.GetUtcNow();
        if (!conn.LastActivitySyncAtUtc.HasValue || utcNow - conn.LastActivitySyncAtUtc.Value > maxAge)
        {
            await SyncAsync(fullBackfill: false, ct);
        }
    }

    public async Task<Result<ZohoBiginSyncRunResultDto>> SyncAsync(bool fullBackfill, CancellationToken ct)
    {
        if (!_options.Enabled)
            return Error.Validation("ZBIGIN_DISABLED", "Zoho Bigin integration is disabled.");

        if (!await SyncGate.WaitAsync(TimeSpan.FromSeconds(2), ct))
            return Error.Conflict("ZBIGIN_SYNC_IN_PROGRESS", "A Zoho Bigin sync cycle is already running.");

        var sw = Stopwatch.StartNew();
        try
        {
            var conn = await dbContext.ZohoBiginConnections
                .FirstOrDefaultAsync(c => c.ConnectionKey == ZohoBiginConnection.SingletonKey, ct);
            if (conn is null || conn.Status == ZohoBiginConnectionStatus.Disconnected)
                return Error.NotFound("ZBIGIN_NOT_CONNECTED", "Zoho Bigin API Gateway is not connected.");

            var tokRes = await tokenManager.GetValidAccessTokenAsync(false, ct);
            if (tokRes.IsFailure) return tokRes.Error;
            var (dc, _, isPaid) = tokRes.Value;

            Task<Result<string>> GetTok(CancellationToken c) => tokenManager.GetValidAccessTokenAsync(false, c).ContinueWith(t => t.Result.IsSuccess ? Result.Success(t.Result.Value.AccessToken) : Result.Failure<string>(t.Result.Error), c);
            Task<Result<string>> RefreshTok(CancellationToken c) => tokenManager.GetValidAccessTokenAsync(true, c).ContinueWith(t => t.Result.IsSuccess ? Result.Success(t.Result.Value.AccessToken) : Result.Failure<string>(t.Result.Error), c);

            var utcNow = timeProvider.GetUtcNow();
            var schema = string.IsNullOrWhiteSpace(conn.DiscoveredSchemaJson) ? null
                : JsonSerializer.Deserialize<ZohoBiginDiscoveredSchema>(conn.DiscoveredSchemaJson, JsonOptions);

            int apiCalls = 0, usersSynced = 0, pipesSynced = 0, contactsSynced = 0, accountsSynced = 0;
            int activeUpserted = 0, deletedProcessed = 0, auditAppended = 0;
            var needMeta = fullBackfill || !conn.LastMetadataSyncAtUtc.HasValue || (utcNow - conn.LastMetadataSyncAtUtc.Value).TotalHours >= _options.MetadataRefreshHours;
            var needDeleted = fullBackfill || !conn.LastDeletedSyncAtUtc.HasValue || (utcNow - conn.LastDeletedSyncAtUtc.Value).TotalHours >= _options.DeletedSyncIntervalHours;
            var needCounts = fullBackfill || !conn.LastCountReconcileAtUtc.HasValue || (utcNow - conn.LastCountReconcileAtUtc.Value).TotalHours >= 24;
            var watermark = fullBackfill ? (DateTimeOffset?)null : conn.LastActivitySyncAtUtc?.AddMinutes(-2);
            var imsHeader = !fullBackfill && conn.SupportsIfModifiedSince ? conn.LastActivitySyncAtUtc : null;

            // Step 1 & 2: Hydrate Users + Parent Caches (Pipelines, Contacts, Accounts) via paginated GET
            if (needMeta)
            {
                var uRes = await apiClient.FetchAllPagesAsync(dc, "users", "type=AllUsers", GetTok, RefreshTok, null, isPaid, null, 15, ct);
                if (uRes.IsSuccess) { apiCalls += uRes.Value.ApiCallsUsed; usersSynced = await UpsertParentBatchAsync("Users", uRes.Value.Records, utcNow, ct); }
            }

            foreach (var (kind, fields) in new[] { ("Pipelines", ZohoBiginSyncHelpers.PipelineFields), ("Contacts", ZohoBiginSyncHelpers.ContactFields), ("Accounts", ZohoBiginSyncHelpers.AccountFields) })
            {
                var q = $"fields={fields}&sort_by=Modified_Time&sort_order=desc";
                Func<JsonElement, bool>? stop = watermark.HasValue ? el => ZohoBiginJsonHelpers.ParseTimestamp(el, "Modified_Time") is { } mt && mt < watermark.Value : null;
                var pRes = await apiClient.FetchAllPagesAsync(dc, kind, q, GetTok, RefreshTok, imsHeader, isPaid, stop, fullBackfill ? 40 : 10, ct);
                if (pRes.IsFailure) { logger.LogWarning("Zoho Bigin parent cache sync failed for {Kind}: {Error}", kind, pRes.Error.Message); continue; }
                apiCalls += pRes.Value.ApiCallsUsed;
                var count = await UpsertParentBatchAsync(kind, pRes.Value.Records, utcNow, ct);
                if (kind == "Pipelines") pipesSynced = count; else if (kind == "Contacts") contactsSynced = count; else accountsSynced = count;
            }

            var parentIndex = ZohoBiginParentLookupIndex.FromRecords(await dbContext.ZohoBiginParentCacheRecords.AsNoTracking().ToListAsync(ct));

            // Step 3: Poll Active Tasks, Events, Calls (+ optional Notes)
            var modules = new List<string> { "Tasks", "Events", "Calls" };
            if (_options.IncludeNotesModule && (schema is null || schema.NotesAvailable)) modules.Add("Notes");

            var candidateAuditEvents = new List<ZohoBiginAuditEvent>();
            foreach (var mod in modules)
            {
                var fields = ZohoBiginSyncHelpers.BuildFieldParam(mod, schema);
                var q = $"fields={Uri.EscapeDataString(fields)}&sort_by=Modified_Time&sort_order=desc";
                Func<JsonElement, bool>? stop = watermark.HasValue ? el => ZohoBiginJsonHelpers.ParseTimestamp(el, "Modified_Time") is { } mt && mt < watermark.Value : null;
                var actRes = await apiClient.FetchAllPagesAsync(dc, mod, q, GetTok, RefreshTok, imsHeader, isPaid, stop, fullBackfill ? 50 : 15, ct);
                if (actRes.IsFailure)
                {
                    if (mod == "Notes") { logger.LogInformation("Skipping optional Notes module: {Msg}", actRes.Error.Message); continue; }
                    return await FailSyncAsync(conn, actRes.Error, sw, ct);
                }
                apiCalls += actRes.Value.ApiCallsUsed;
                if (actRes.Value.Records.Count == 0) continue;

                var ids = actRes.Value.Records.Select(r => ZohoBiginJsonHelpers.Str(r, "id")).Where(id => !string.IsNullOrWhiteSpace(id)).Cast<string>().Distinct().ToArray();
                var existingMap = await dbContext.ZohoBiginActivitySnapshots
                    .Where(s => s.Module == mod && ids.Contains(s.BiginRecordId))
                    .ToDictionaryAsync(s => s.BiginRecordId, ct);

                foreach (var rec in actRes.Value.Records)
                {
                    var id = ZohoBiginJsonHelpers.Str(rec, "id");
                    if (string.IsNullOrWhiteSpace(id)) continue;
                    existingMap.TryGetValue(id, out var prev);
                    var (snap, newEvts) = ZohoBiginAuditReconstructor.ProcessActiveRecord(mod, rec, prev, parentIndex, conn.OrgTimeZone, utcNow);
                    if (prev is null) { await dbContext.ZohoBiginActivitySnapshots.AddAsync(snap, ct); existingMap[id] = snap; }
                    else { prev.ApplyActiveUpdate(snap); }
                    activeUpserted++;
                    candidateAuditEvents.AddRange(newEvts);
                }
                await dbContext.SaveChangesAsync(ct);
            }

            // Step 4: Poll /deleted?type=all (omitting {record_id}!)
            if (needDeleted)
            {
                foreach (var mod in modules)
                {
                    var delRes = await apiClient.FetchAllPagesAsync(dc, $"{mod}/deleted", "type=all", GetTok, RefreshTok, null, isPaid, null, 15, ct);
                    if (delRes.IsFailure) continue;
                    apiCalls += delRes.Value.ApiCallsUsed;
                    if (delRes.Value.Records.Count == 0) continue;

                    var ids = delRes.Value.Records.Select(r => ZohoBiginJsonHelpers.Str(r, "id")).Where(id => !string.IsNullOrWhiteSpace(id)).Cast<string>().Distinct().ToArray();
                    var snapMap = await dbContext.ZohoBiginActivitySnapshots
                        .Where(s => s.Module == mod && ids.Contains(s.BiginRecordId))
                        .ToDictionaryAsync(s => s.BiginRecordId, ct);

                    foreach (var rec in delRes.Value.Records)
                    {
                        var id = ZohoBiginJsonHelpers.Str(rec, "id");
                        if (string.IsNullOrWhiteSpace(id)) continue;
                        snapMap.TryGetValue(id, out var archived);
                        var evt = ZohoBiginAuditReconstructor.ProcessDeletedRecord(mod, rec, archived, parentIndex, conn.OrgTimeZone, utcNow);
                        if (evt is not null) { candidateAuditEvents.Add(evt); deletedProcessed++; }
                    }
                    await dbContext.SaveChangesAsync(ct);
                }
            }

            // Step 5: Idempotent insert of new audit events by DedupeKey
            auditAppended = await InsertNewAuditEventsAsync(candidateAuditEvents, ct);

            // Step 6: Daily /actions/count reconciliation
            string? driftSummary = null;
            if (needCounts)
            {
                var parts = new List<string>();
                foreach (var mod in new[] { "Tasks", "Events", "Calls" })
                {
                    var cntRes = await apiClient.GetRawObjectAsync(dc, $"{mod}/actions/count", GetTok, RefreshTok, isPaid, ct);
                    if (cntRes.IsSuccess && cntRes.Value.Root.TryGetProperty("count", out var cProp) && cProp.TryGetInt32(out var remoteCount))
                    {
                        apiCalls += cntRes.Value.ApiCallsUsed;
                        var localCount = await dbContext.ZohoBiginActivitySnapshots.AsNoTracking().CountAsync(s => s.Module == mod && !s.IsDeleted, ct);
                        parts.Add($"{mod}: {localCount}/{remoteCount}");
                    }
                }
                if (parts.Count > 0) driftSummary = string.Join(" | ", parts);
            }

            sw.Stop();
            var result = new ZohoBiginSyncRunResultDto(
                true, sw.ElapsedMilliseconds, apiCalls, pipesSynced, contactsSynced, accountsSynced,
                usersSynced, activeUpserted, deletedProcessed, auditAppended, driftSummary, null, utcNow);

            conn.RecordSyncSuccess(utcNow, needMeta, needDeleted, needCounts, JsonSerializer.Serialize(result, JsonOptions));
            await dbContext.SaveChangesAsync(ct);
            return result;
        }
        finally
        {
            SyncGate.Release();
        }
    }

    private async Task<int> UpsertParentBatchAsync(string kind, List<JsonElement> records, DateTimeOffset utcNow, CancellationToken ct)
    {
        if (records.Count == 0) return 0;
        var ids = records.Select(r => ZohoBiginJsonHelpers.Str(r, "id")).Where(id => !string.IsNullOrWhiteSpace(id)).Cast<string>().Distinct().ToArray();
        var existing = await dbContext.ZohoBiginParentCacheRecords.Where(p => p.EntityKind == kind && ids.Contains(p.BiginRecordId)).ToDictionaryAsync(p => p.BiginRecordId, ct);
        var count = 0;
        foreach (var el in records)
        {
            var mapped = ZohoBiginSyncHelpers.MapParentRecord(kind, el, utcNow);
            if (string.IsNullOrWhiteSpace(mapped.BiginRecordId)) continue;
            if (existing.TryGetValue(mapped.BiginRecordId, out var prev))
                prev.UpdateFrom(mapped.DisplayName, mapped.Email, mapped.AccountId, mapped.AccountName, mapped.PipelineName, mapped.SubPipelineName, mapped.ContactId, mapped.ContactName, mapped.Stage, mapped.BiginModifiedAtUtc, utcNow);
            else { await dbContext.ZohoBiginParentCacheRecords.AddAsync(mapped, ct); existing[mapped.BiginRecordId] = mapped; }
            count++;
        }
        await dbContext.SaveChangesAsync(ct);
        return count;
    }

    private async Task<int> InsertNewAuditEventsAsync(List<ZohoBiginAuditEvent> candidates, CancellationToken ct)
    {
        if (candidates.Count == 0) return 0;
        var uniqueByKey = candidates.GroupBy(e => e.DedupeKey, StringComparer.Ordinal).Select(g => g.First()).ToArray();
        var keys = uniqueByKey.Select(e => e.DedupeKey).ToArray();
        var existingKeys = await dbContext.ZohoBiginAuditEvents.AsNoTracking().Where(e => keys.Contains(e.DedupeKey)).Select(e => e.DedupeKey).ToHashSetAsync(StringComparer.Ordinal, ct);
        var toInsert = uniqueByKey.Where(e => !existingKeys.Contains(e.DedupeKey)).ToArray();
        if (toInsert.Length == 0) return 0;
        await dbContext.ZohoBiginAuditEvents.AddRangeAsync(toInsert, ct);
        await dbContext.SaveChangesAsync(ct);
        return toInsert.Length;
    }

    private async Task<Result<ZohoBiginSyncRunResultDto>> FailSyncAsync(ZohoBiginConnection conn, Error err, Stopwatch sw, CancellationToken ct)
    {
        sw.Stop();
        if (err.Code is "ZBIGIN_OAUTH_SCOPE_MISMATCH" or "ZBIGIN_REAUTH_REQUIRED") conn.MarkNeedsReauthorization(err.Code, err.Message);
        else conn.RecordSyncFailure(err.Code, err.Message);
        await dbContext.SaveChangesAsync(ct);
        return err;
    }
}
