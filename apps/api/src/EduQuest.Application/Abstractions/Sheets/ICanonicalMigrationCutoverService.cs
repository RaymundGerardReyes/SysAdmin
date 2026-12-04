using EduQuest.Domain.Common;

namespace EduQuest.Application.Abstractions.Sheets;

public sealed record PrefetchedWorkbookSnapshot(
    string SpreadsheetId,
    string ComputedManifestHash,
    IReadOnlyList<RawSheetTabPayload> Tabs,
    DateTimeOffset FetchedAtUtc);

public sealed record CutoverProvenanceRecord(
    string SourceSheetName,
    int SourceRowNumber,
    string SourceRowHash,
    string TargetEntityType,
    string TargetBusinessId);

public sealed record ControlledCutoverUpsertStats(
    int SourceRowCount,
    int StagedValidCount,
    int QuarantinedExceptionCount,
    int SkippedEmptyCount,
    IReadOnlyList<CutoverProvenanceRecord> Provenance);

public interface ICanonicalMigrationCutoverService
{
    Task<PrefetchedWorkbookSnapshot> FetchAndHashSnapshotAsync(
        string spreadsheetId,
        CancellationToken ct);

    Task<Result<ControlledCutoverUpsertStats>> ApplyIdempotentUpsertsAsync(
        PrefetchedWorkbookSnapshot snapshot,
        string actorId,
        DateTimeOffset utcNow,
        CancellationToken ct);
}
