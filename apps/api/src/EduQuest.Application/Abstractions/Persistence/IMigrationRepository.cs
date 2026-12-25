using EduQuest.Domain.Migration.Contracts;
using EduQuest.Domain.Migration.Quality;
using EduQuest.Domain.Migration.Rehearsals;
using EduQuest.Domain.Migration.Sync;

namespace EduQuest.Application.Abstractions.Persistence;

public sealed record ContractRegistryStatusDto(
    string ContractKey,
    string SheetTabName,
    string ContractVersion,
    string ExpectedFingerprint,
    string? ObservedFingerprint,
    string Status,
    DateTimeOffset EvaluatedAtUtc);

public sealed record DataQualityExceptionDto(
    Guid Id,
    Guid? MigrationRunId,
    string RuleCode,
    string Severity,
    string SourceSheetName,
    int SourceRowNumber,
    string? SourceBusinessKey,
    string FieldName,
    string Description,
    bool IsBlocking,
    string Disposition,
    string? ResolutionNotes,
    DateTimeOffset? ResolvedAtUtc,
    long RowVersion);

public sealed record MigrationReconciliationScorecardDto(
    Guid RunId,
    string WorkbookId,
    string ManifestHash,
    bool IsDryRun,
    int SourceRowCount,
    int StagedValidCount,
    int QuarantinedExceptionCount,
    int SkippedEmptyCount,
    int UnresolvedBlockingCount,
    bool IsCountEquationBalanced,
    string Status,
    string SummaryNotes,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset CompletedAtUtc);

public interface IMigrationRepository
{
    Task<ContractRegistrySnapshot?> GetContractSnapshotAsync(string contractKey, CancellationToken ct);
    Task<IReadOnlyList<ContractRegistryStatusDto>> ListContractStatusesAsync(CancellationToken ct);
    Task AddContractSnapshotAsync(ContractRegistrySnapshot snapshot, CancellationToken ct);

    Task<DataQualityException?> GetQualityExceptionByIdAsync(Guid id, CancellationToken ct);
    Task<CursorPage<DataQualityExceptionDto>> ListQualityExceptionsAsync(
        Guid? migrationRunId,
        bool? blockingOnly,
        QualityDisposition? disposition,
        string? cursor,
        int limit,
        CancellationToken ct);
    Task<int> CountUnresolvedBlockingExceptionsAsync(Guid? migrationRunId, CancellationToken ct);
    Task<int> CountUnresolvedBlockingExceptionsForWorkbookAsync(string workbookId, CancellationToken ct);
    Task AddQualityExceptionsAsync(IEnumerable<DataQualityException> exceptions, CancellationToken ct);

    Task<MigrationRun?> GetRunByIdAsync(Guid runId, CancellationToken ct);
    Task<MigrationReconciliationScorecardDto?> GetScorecardByIdAsync(Guid runId, CancellationToken ct);
    Task<IReadOnlyList<MigrationReconciliationScorecardDto>> ListRecentScorecardsAsync(int limit, CancellationToken ct);
    Task<bool> HasPassingRehearsalForManifestAsync(string workbookId, string manifestHash, CancellationToken ct);
    Task AddRunAsync(MigrationRun run, IEnumerable<SourceRecordProvenance> provenanceRows, CancellationToken ct);

    Task<IReadOnlyList<LoginRegistryShadowRow>> GetAllShadowRowsAsync(CancellationToken ct);
    Task AddShadowRowAsync(LoginRegistryShadowRow row, CancellationToken ct);
}
