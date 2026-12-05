using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Migration.Contracts;
using EduQuest.Domain.Migration.Quality;
using EduQuest.Domain.Migration.Rehearsals;
using EduQuest.Domain.Migration.Sync;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Migration;

public sealed class MigrationRepository(EduQuestDbContext dbContext) : IMigrationRepository
{
    public Task<ContractRegistrySnapshot?> GetContractSnapshotAsync(string contractKey, CancellationToken ct) =>
        dbContext.ContractRegistrySnapshots.FirstOrDefaultAsync(c => c.ContractKey == contractKey, ct);

    public async Task<IReadOnlyList<ContractRegistryStatusDto>> ListContractStatusesAsync(CancellationToken ct) =>
        await dbContext.ContractRegistrySnapshots.AsNoTracking()
            .OrderBy(c => c.ContractKey)
            .Select(c => new ContractRegistryStatusDto(
                c.ContractKey,
                c.SheetTabName,
                c.ContractVersion,
                c.ExpectedFingerprint.Value,
                c.ObservedFingerprint != null ? c.ObservedFingerprint.Value : null,
                c.Status.ToString(),
                c.EvaluatedAtUtc))
            .ToListAsync(ct);

    public Task AddContractSnapshotAsync(ContractRegistrySnapshot snapshot, CancellationToken ct) =>
        dbContext.ContractRegistrySnapshots.AddAsync(snapshot, ct).AsTask();

    public Task<DataQualityException?> GetQualityExceptionByIdAsync(Guid id, CancellationToken ct) =>
        dbContext.DataQualityExceptions.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task<CursorPage<DataQualityExceptionDto>> ListQualityExceptionsAsync(
        Guid? migrationRunId,
        bool? blockingOnly,
        QualityDisposition? disposition,
        string? cursor,
        int limit,
        CancellationToken ct)
    {
        var query = dbContext.DataQualityExceptions.AsNoTracking().AsQueryable();

        if (migrationRunId.HasValue)
            query = query.Where(x => x.MigrationRunId == migrationRunId.Value);
        if (blockingOnly == true)
            query = query.Where(x => x.IsBlocking);
        if (disposition.HasValue)
            query = query.Where(x => x.Disposition == disposition.Value);

        if (!string.IsNullOrWhiteSpace(cursor))
        {
            var parts = cursor.Split(':', 2);
            if (parts.Length == 2 && (parts[0] is "0" or "1") && Guid.TryParse(parts[1], out var compositeId))
            {
                var isBlk = parts[0] == "1";
                query = isBlk
                    ? query.Where(x => (x.IsBlocking && x.Id.CompareTo(compositeId) > 0) || !x.IsBlocking)
                    : query.Where(x => !x.IsBlocking && x.Id.CompareTo(compositeId) > 0);
            }
            else if (Guid.TryParse(cursor, out var cursorId))
                query = query.Where(x => x.Id.CompareTo(cursorId) > 0);
        }

        var rows = await query
            .OrderByDescending(x => x.IsBlocking)
            .ThenBy(x => x.Id)
            .Select(x => new DataQualityExceptionDto(
                x.Id,
                x.MigrationRunId,
                x.RuleCode,
                x.Severity,
                x.SourceSheetName,
                x.SourceRowNumber,
                x.SourceBusinessKey,
                x.FieldName,
                x.Description,
                x.IsBlocking,
                x.Disposition.ToString(),
                x.ResolutionNotes,
                x.ResolvedAtUtc,
                x.RowVersion))
            .Take(limit + 1)
            .ToListAsync(ct);

        var hasMore = rows.Count > limit;
        var items = hasMore ? rows.Take(limit).ToArray() : rows.ToArray();
        var nextCursor = hasMore && items.Length > 0 ? $"{(items[^1].IsBlocking ? 1 : 0)}:{items[^1].Id}" : null;

        return new CursorPage<DataQualityExceptionDto>(items, nextCursor, hasMore);
    }

    public Task<int> CountUnresolvedBlockingExceptionsAsync(Guid? migrationRunId, CancellationToken ct)
    {
        var query = dbContext.DataQualityExceptions.AsNoTracking()
            .Where(x => x.IsBlocking && x.Disposition == QualityDisposition.Blocking);
        if (migrationRunId.HasValue)
            query = query.Where(x => x.MigrationRunId == migrationRunId.Value);
        return query.CountAsync(ct);
    }

    public Task<int> CountUnresolvedBlockingExceptionsForWorkbookAsync(string workbookId, CancellationToken ct)
    {
        var runIds = dbContext.MigrationRuns.AsNoTracking()
            .Where(r => r.WorkbookId == workbookId)
            .Select(r => r.Id);

        return dbContext.DataQualityExceptions.AsNoTracking()
            .Where(x => x.IsBlocking
                && x.Disposition == QualityDisposition.Blocking
                && (x.MigrationRunId == null || runIds.Contains(x.MigrationRunId.Value)))
            .CountAsync(ct);
    }

    public Task AddQualityExceptionsAsync(IEnumerable<DataQualityException> exceptions, CancellationToken ct) =>
        dbContext.DataQualityExceptions.AddRangeAsync(exceptions, ct);

    public Task<MigrationRun?> GetRunByIdAsync(Guid runId, CancellationToken ct) =>
        dbContext.MigrationRuns.FirstOrDefaultAsync(r => r.Id == runId, ct);

    public async Task<MigrationReconciliationScorecardDto?> GetScorecardByIdAsync(Guid runId, CancellationToken ct)
    {
        var run = await dbContext.MigrationRuns.AsNoTracking().FirstOrDefaultAsync(r => r.Id == runId, ct);
        return run is null ? null : MapScorecard(run);
    }

    public async Task<IReadOnlyList<MigrationReconciliationScorecardDto>> ListRecentScorecardsAsync(int limit, CancellationToken ct)
    {
        var runs = await dbContext.MigrationRuns.AsNoTracking()
            .OrderByDescending(r => r.CompletedAtUtc)
            .ThenByDescending(r => r.Id)
            .Take(limit)
            .ToListAsync(ct);
        return runs.Select(MapScorecard).ToArray();
    }

    public Task<bool> HasPassingRehearsalForManifestAsync(string workbookId, string manifestHash, CancellationToken ct) =>
        dbContext.MigrationRuns.AsNoTracking().AnyAsync(
            r => r.WorkbookId == workbookId
                && r.ManifestHash == manifestHash
                && r.IsDryRun
                && r.Status == ReconciliationStatus.Passed
                && r.UnresolvedBlockingCount == 0
                && r.SourceRowCount == (r.StagedValidCount + r.QuarantinedExceptionCount + r.SkippedEmptyCount),
            ct);

    public async Task AddRunAsync(MigrationRun run, IEnumerable<SourceRecordProvenance> provenanceRows, CancellationToken ct)
    {
        await dbContext.MigrationRuns.AddAsync(run, ct);
        await dbContext.SourceRecordProvenances.AddRangeAsync(provenanceRows, ct);
    }

    public async Task<IReadOnlyList<LoginRegistryShadowRow>> GetAllShadowRowsAsync(CancellationToken ct) =>
        await dbContext.LoginRegistryShadowRows.ToListAsync(ct);

    public Task AddShadowRowAsync(LoginRegistryShadowRow row, CancellationToken ct) =>
        dbContext.LoginRegistryShadowRows.AddAsync(row, ct).AsTask();

    private static MigrationReconciliationScorecardDto MapScorecard(MigrationRun r) =>
        new(
            r.Id,
            r.WorkbookId,
            r.ManifestHash,
            r.IsDryRun,
            r.SourceRowCount,
            r.StagedValidCount,
            r.QuarantinedExceptionCount,
            r.SkippedEmptyCount,
            r.UnresolvedBlockingCount,
            r.SourceRowCount == (r.StagedValidCount + r.QuarantinedExceptionCount + r.SkippedEmptyCount),
            r.Status.ToString(),
            r.SummaryNotes,
            r.StartedAtUtc,
            r.CompletedAtUtc);
}
