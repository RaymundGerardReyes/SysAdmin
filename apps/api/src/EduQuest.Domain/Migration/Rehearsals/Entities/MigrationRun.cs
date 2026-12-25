using EduQuest.Domain.Common;

namespace EduQuest.Domain.Migration.Rehearsals;

public sealed class MigrationRun : AggregateRoot<Guid>
{
    private MigrationRun(
        Guid id,
        string workbookId,
        string manifestHash,
        bool isDryRun,
        int sourceRowCount,
        int stagedValidCount,
        int quarantinedExceptionCount,
        int skippedEmptyCount,
        int unresolvedBlockingCount,
        ReconciliationStatus status,
        string summaryNotes,
        DateTimeOffset startedAtUtc,
        DateTimeOffset completedAtUtc)
        : base(id)
    {
        WorkbookId = workbookId;
        ManifestHash = manifestHash;
        IsDryRun = isDryRun;
        SourceRowCount = sourceRowCount;
        StagedValidCount = stagedValidCount;
        QuarantinedExceptionCount = quarantinedExceptionCount;
        SkippedEmptyCount = skippedEmptyCount;
        UnresolvedBlockingCount = unresolvedBlockingCount;
        Status = status;
        SummaryNotes = summaryNotes;
        StartedAtUtc = startedAtUtc;
        CompletedAtUtc = completedAtUtc;
    }

    private MigrationRun()
    {
        WorkbookId = string.Empty;
        ManifestHash = string.Empty;
        SummaryNotes = string.Empty;
    }

    public string WorkbookId { get; private set; }
    public string ManifestHash { get; private set; }
    public bool IsDryRun { get; private set; }
    public int SourceRowCount { get; private set; }
    public int StagedValidCount { get; private set; }
    public int QuarantinedExceptionCount { get; private set; }
    public int SkippedEmptyCount { get; private set; }
    public int UnresolvedBlockingCount { get; private set; }
    public ReconciliationStatus Status { get; private set; }
    public string SummaryNotes { get; private set; }
    public DateTimeOffset StartedAtUtc { get; private set; }
    public DateTimeOffset CompletedAtUtc { get; private set; }

    public static MigrationRun RecordCompletedRehearsal(
        string workbookId,
        string manifestHash,
        bool isDryRun,
        int sourceRowCount,
        int stagedValidCount,
        int quarantinedExceptionCount,
        int skippedEmptyCount,
        int unresolvedBlockingCount,
        DateTimeOffset startedAtUtc,
        DateTimeOffset completedAtUtc)
    {
        if (string.IsNullOrWhiteSpace(workbookId))
            throw new DomainException("WORKBOOK_ID_REQUIRED", "Source workbook ID is required.");
        if (string.IsNullOrWhiteSpace(manifestHash))
            throw new DomainException("MANIFEST_HASH_REQUIRED", "Migration manifest hash is required.");

        var verdict = ReconciliationEquationPolicy.Evaluate(
            sourceRowCount,
            stagedValidCount,
            quarantinedExceptionCount,
            skippedEmptyCount,
            unresolvedBlockingCount);

        var run = new MigrationRun(
            Guid.CreateVersion7(),
            workbookId.Trim(),
            manifestHash.Trim(),
            isDryRun,
            sourceRowCount,
            stagedValidCount,
            quarantinedExceptionCount,
            skippedEmptyCount,
            unresolvedBlockingCount,
            verdict.Status,
            verdict.Summary,
            startedAtUtc,
            completedAtUtc);

        run.RaiseDomainEvent(new MigrationRehearsalCompletedDomainEvent(
            run.Id,
            run.ManifestHash,
            run.Status,
            run.SourceRowCount,
            run.StagedValidCount,
            run.QuarantinedExceptionCount,
            completedAtUtc));

        return run;
    }
}
