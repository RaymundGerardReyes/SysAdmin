using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using EduQuest.Domain.Migration.Rehearsals;

namespace EduQuest.Application.Features.Migration.Rehearsals.Commands.ExecuteMigrationRehearsal;

public sealed class ExecuteMigrationRehearsalHandler(
    IMigrationRepository migrationRepository,
    TimeProvider timeProvider)
    : IControlledCommandHandler<ExecuteMigrationRehearsalCommand, MigrationReconciliationScorecardDto>
{
    public async Task<Result<MigrationReconciliationScorecardDto>> HandleAsync(
        ExecuteMigrationRehearsalCommand command,
        CancellationToken ct)
    {
        var utcNow = timeProvider.GetUtcNow();
        var unresolvedBlocking = await migrationRepository.CountUnresolvedBlockingExceptionsAsync(null, ct);

        var run = MigrationRun.RecordCompletedRehearsal(
            command.WorkbookId,
            command.ManifestHash,
            command.IsDryRun,
            command.SourceRowCount,
            command.StagedValidCount,
            command.QuarantinedExceptionCount,
            command.SkippedEmptyCount,
            unresolvedBlocking,
            utcNow,
            utcNow);

        var provenance = (command.ProvenanceSample ?? [])
            .Select(p => SourceRecordProvenance.Create(
                run.Id,
                p.SourceSheetName,
                p.SourceRowNumber,
                p.SourceRowHash,
                p.TargetEntityType,
                p.TargetBusinessId,
                utcNow))
            .ToArray();

        await migrationRepository.AddRunAsync(run, provenance, ct);

        var isBalanced = command.SourceRowCount ==
            (command.StagedValidCount + command.QuarantinedExceptionCount + command.SkippedEmptyCount);

        return new MigrationReconciliationScorecardDto(
            run.Id,
            run.WorkbookId,
            run.ManifestHash,
            run.IsDryRun,
            run.SourceRowCount,
            run.StagedValidCount,
            run.QuarantinedExceptionCount,
            run.SkippedEmptyCount,
            run.UnresolvedBlockingCount,
            isBalanced,
            run.Status.ToString(),
            run.SummaryNotes,
            run.StartedAtUtc,
            run.CompletedAtUtc);
    }
}
