using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Domain.Common;
using EduQuest.Domain.Migration.Rehearsals;
using FluentValidation;

namespace EduQuest.Application.Features.Migration.Rehearsals.Commands.ExecuteControlledCutover;

public sealed record ExecuteControlledMigrationCutoverCommand(
    string WorkbookId,
    string ContractKey,
    string ManifestHash,
    string AuditReason,
    [property: System.Text.Json.Serialization.JsonIgnore] PrefetchedWorkbookSnapshot PrefetchedSnapshot,
    string IdempotencyKey)
    : IControlledCommand<MigrationReconciliationScorecardDto>, ISchemaContractGuardedCommand
{
    public string CommandName => "Migration.ExecuteControlledCutover";
    public string? TargetEntityType => nameof(MigrationRun);
    public string? TargetEntityId => WorkbookId;
    public string? SourceSpreadsheetId => WorkbookId;
}

public sealed class ExecuteControlledMigrationCutoverValidator
    : AbstractValidator<ExecuteControlledMigrationCutoverCommand>
{
    public ExecuteControlledMigrationCutoverValidator()
    {
        RuleFor(x => x.WorkbookId).NotEmpty().MaximumLength(128);
        RuleFor(x => x.ContractKey).NotEmpty().MaximumLength(80);
        RuleFor(x => x.ManifestHash).NotEmpty().MaximumLength(128);
        RuleFor(x => x.AuditReason).NotEmpty().MinimumLength(10).MaximumLength(500);
        RuleFor(x => x.PrefetchedSnapshot).NotNull();
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class ExecuteControlledMigrationCutoverHandler(
    IMigrationRepository migrationRepository,
    ICanonicalMigrationCutoverService cutoverService,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<ExecuteControlledMigrationCutoverCommand, MigrationReconciliationScorecardDto>
{
    public async Task<Result<MigrationReconciliationScorecardDto>> HandleAsync(
        ExecuteControlledMigrationCutoverCommand command,
        CancellationToken ct)
    {
        var workbookId = command.WorkbookId.Trim();
        var expectedHash = command.ManifestHash.Trim();

        if (!string.Equals(command.PrefetchedSnapshot.ComputedManifestHash, expectedHash, StringComparison.OrdinalIgnoreCase))
        {
            return Error.Conflict(
                "MIGRATION_MANIFEST_DRIFT",
                $"Live workbook hash '{command.PrefetchedSnapshot.ComputedManifestHash}' does not match approved rehearsal manifest '{expectedHash}'. Re-run rehearsal before cutover.");
        }

        var unresolvedBlocking = await migrationRepository
            .CountUnresolvedBlockingExceptionsForWorkbookAsync(workbookId, ct);
        if (unresolvedBlocking > 0)
        {
            return Error.PreconditionFailed(
                "MIGRATION_BLOCKING_EXCEPTIONS_EXIST",
                $"Cannot execute live cutover while {unresolvedBlocking} unresolved blocking quality exception(s) remain.");
        }

        var hasPassingRehearsal = await migrationRepository
            .HasPassingRehearsalForManifestAsync(workbookId, expectedHash, ct);
        if (!hasPassingRehearsal)
        {
            return Error.PreconditionFailed(
                "MIGRATION_PASSING_REHEARSAL_REQUIRED",
                $"No balanced PASS dry-run rehearsal exists for workbook '{workbookId}' with manifest '{expectedHash}'.");
        }

        var startedAt = timeProvider.GetUtcNow();
        var upsertResult = await cutoverService.ApplyIdempotentUpsertsAsync(
            command.PrefetchedSnapshot,
            actorContext.ActorId,
            startedAt,
            ct);

        if (upsertResult.IsFailure)
        {
            return Result<MigrationReconciliationScorecardDto>.Failure(upsertResult.Error);
        }

        var stats = upsertResult.Value;
        var completedAt = timeProvider.GetUtcNow();
        var run = MigrationRun.RecordCompletedRehearsal(
            workbookId,
            expectedHash,
            isDryRun: false,
            stats.SourceRowCount,
            stats.StagedValidCount,
            stats.QuarantinedExceptionCount,
            stats.SkippedEmptyCount,
            unresolvedBlockingCount: 0,
            startedAt,
            completedAt);

        var provenance = stats.Provenance
            .Select(p => SourceRecordProvenance.Create(
                run.Id,
                p.SourceSheetName,
                p.SourceRowNumber,
                p.SourceRowHash,
                p.TargetEntityType,
                p.TargetBusinessId,
                completedAt))
            .ToArray();

        await migrationRepository.AddRunAsync(run, provenance, ct);

        var isBalanced = stats.SourceRowCount ==
            (stats.StagedValidCount + stats.QuarantinedExceptionCount + stats.SkippedEmptyCount);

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
