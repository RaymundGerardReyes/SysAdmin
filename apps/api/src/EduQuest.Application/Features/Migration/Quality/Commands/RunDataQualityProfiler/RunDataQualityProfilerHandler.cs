using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Migration.Quality;

namespace EduQuest.Application.Features.Migration.Quality.Commands.RunDataQualityProfiler;

public sealed class RunDataQualityProfilerHandler(IMigrationRepository migrationRepository)
    : IControlledCommandHandler<RunDataQualityProfilerCommand, DataQualityProfileResultDto>
{
    public async Task<Result<DataQualityProfileResultDto>> HandleAsync(
        RunDataQualityProfilerCommand command,
        CancellationToken ct)
    {
        var entities = command.Findings
            .Select(f => DataQualityException.Create(
                command.MigrationRunId,
                f.RuleCode,
                f.Severity,
                f.SourceSheetName,
                f.SourceRowNumber,
                f.SourceBusinessKey,
                f.FieldName,
                f.Description,
                f.IsBlocking))
            .ToArray();

        if (entities.Length > 0)
        {
            await migrationRepository.AddQualityExceptionsAsync(entities, ct);
        }

        var blocking = entities.Count(e => e.IsBlocking);
        var warnings = entities.Length - blocking;
        var verdict = blocking > 0 ? "BLOCK" : (warnings > 0 ? "WARN" : "ALLOW");

        return new DataQualityProfileResultDto(entities.Length, blocking, warnings, verdict);
    }
}

public sealed class TriageQualityExceptionHandler(
    IMigrationRepository migrationRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<TriageQualityExceptionCommand, DataQualityExceptionDto>
{
    public async Task<Result<DataQualityExceptionDto>> HandleAsync(
        TriageQualityExceptionCommand command,
        CancellationToken ct)
    {
        var ex = await migrationRepository.GetQualityExceptionByIdAsync(command.ExceptionId, ct);
        if (ex is null)
        {
            return Error.NotFound("QUALITY_EXCEPTION_NOT_FOUND", "Quality exception was not found.");
        }

        if (ex.RowVersion != command.ExpectedRowVersion)
        {
            return Error.Conflict("OPTIMISTIC_CONCURRENCY_CONFLICT", "Quality exception modified by another actor. Reload and retry.");
        }

        ex.Triage(command.Disposition, command.ResolutionNotes, actorContext.ActorId, timeProvider.GetUtcNow());

        return new DataQualityExceptionDto(
            ex.Id,
            ex.MigrationRunId,
            ex.RuleCode,
            ex.Severity,
            ex.SourceSheetName,
            ex.SourceRowNumber,
            ex.SourceBusinessKey,
            ex.FieldName,
            ex.Description,
            ex.IsBlocking,
            ex.Disposition.ToString(),
            ex.ResolutionNotes,
            ex.ResolvedAtUtc,
            ex.RowVersion + 1);
    }
}

public sealed class ListQualityExceptionsHandler(IMigrationRepository migrationRepository)
    : IQueryHandler<ListQualityExceptionsQuery, CursorPage<DataQualityExceptionDto>>
{
    public async Task<Result<CursorPage<DataQualityExceptionDto>>> HandleAsync(
        ListQualityExceptionsQuery query,
        CancellationToken ct) =>
        Result<CursorPage<DataQualityExceptionDto>>.Success(
            await migrationRepository.ListQualityExceptionsAsync(
                query.MigrationRunId,
                query.BlockingOnly,
                query.Disposition,
                query.Cursor,
                query.Limit,
                ct));
}
