using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using EduQuest.Domain.Governance.SafeRestore;

namespace EduQuest.Application.Features.Governance.SafeRestore.Queries;

public sealed record CompareRecordVersionDiffQuery(
    Guid TargetVersionId,
    IReadOnlyCollection<string>? FieldMask = null)
    : IQuery<RecordVersionDiffDto>
{
    public string QueryName => "Governance.CompareRecordVersionDiff";
    public string? TargetEntityType => "RecordVersion";
    public string? TargetEntityId => TargetVersionId.ToString();
}

public sealed record RecordVersionDiffDto(
    Guid TargetVersionId,
    string EntityType,
    string EntityId,
    int TargetVersionNumber,
    long CurrentLiveRowVersion,
    string CurrentLiveSnapshotJson,
    bool HasBlockingConflicts,
    IReadOnlyList<FieldRestoreDiffItem> FieldDiffs);

public sealed class CompareRecordVersionDiffHandler(
    IRecordVersionRepository versionRepository,
    IEnumerable<ISafeRestoreTargetApplier> appliers)
    : IQueryHandler<CompareRecordVersionDiffQuery, RecordVersionDiffDto>
{
    public async Task<Result<RecordVersionDiffDto>> HandleAsync(
        CompareRecordVersionDiffQuery query,
        CancellationToken ct)
    {
        var targetVersion = await versionRepository.GetByIdAsync(query.TargetVersionId, ct);
        if (targetVersion is null)
        {
            return Error.NotFound("RECORD_VERSION_NOT_FOUND", "The requested record version snapshot was not found.");
        }

        var applier = appliers.FirstOrDefault(a =>
            string.Equals(a.EntityType, targetVersion.EntityType, StringComparison.OrdinalIgnoreCase));

        if (applier is null)
        {
            return Error.PreconditionFailed(
                "SAFE_RESTORE_UNSUPPORTED_ENTITY",
                $"Entity type '{targetVersion.EntityType}' does not support SafeRestore.");
        }

        var live = await applier.GetLiveSnapshotAsync(targetVersion.EntityId, ct);
        if (live is null)
        {
            return Error.NotFound(
                "LIVE_RECORD_NOT_FOUND",
                $"Live record '{targetVersion.EntityType}/{targetVersion.EntityId}' was not found.");
        }

        var mask = query.FieldMask is { Count: > 0 } ? FieldRestoreMask.Create(query.FieldMask) : null;
        var analysis = SafeRestoreConflictAnalyzer.Analyze(targetVersion.SnapshotJson, live.SnapshotJson, mask);

        return new RecordVersionDiffDto(
            TargetVersionId: targetVersion.Id,
            EntityType: targetVersion.EntityType,
            EntityId: targetVersion.EntityId,
            TargetVersionNumber: targetVersion.VersionNumber,
            CurrentLiveRowVersion: live.CurrentRowVersion,
            CurrentLiveSnapshotJson: live.SnapshotJson,
            HasBlockingConflicts: analysis.HasBlockingConflicts,
            FieldDiffs: analysis.FieldDiffs);
    }
}
