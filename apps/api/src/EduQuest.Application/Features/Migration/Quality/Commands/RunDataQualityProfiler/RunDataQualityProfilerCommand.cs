using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Migration.Quality;
using FluentValidation;

namespace EduQuest.Application.Features.Migration.Quality.Commands.RunDataQualityProfiler;

public sealed record QualityExceptionInput(
    string RuleCode,
    string Severity,
    string SourceSheetName,
    int SourceRowNumber,
    string? SourceBusinessKey,
    string FieldName,
    string Description,
    bool IsBlocking);

public sealed record RunDataQualityProfilerCommand(
    Guid? MigrationRunId,
    IReadOnlyList<QualityExceptionInput> Findings,
    string IdempotencyKey)
    : IControlledCommand<DataQualityProfileResultDto>
{
    public string CommandName => "Migration.RunDataQualityProfiler";
    public string? TargetEntityType => nameof(DataQualityException);
}

public sealed record DataQualityProfileResultDto(
    int TotalFindingsRecorded,
    int BlockingCount,
    int WarningCount,
    string GateVerdict);

public sealed class RunDataQualityProfilerValidator : AbstractValidator<RunDataQualityProfilerCommand>
{
    public RunDataQualityProfilerValidator()
    {
        RuleFor(x => x.Findings).NotNull();
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed record TriageQualityExceptionCommand(
    Guid ExceptionId,
    QualityDisposition Disposition,
    string ResolutionNotes,
    long ExpectedRowVersion,
    string IdempotencyKey)
    : IControlledCommand<DataQualityExceptionDto>
{
    public string CommandName => "Migration.TriageQualityException";
    public string? TargetEntityType => nameof(DataQualityException);
    public string? TargetEntityId => ExceptionId.ToString();
}

public sealed record ListQualityExceptionsQuery(
    Guid? MigrationRunId = null,
    bool? BlockingOnly = null,
    QualityDisposition? Disposition = null,
    string? Cursor = null,
    int Limit = 25)
    : IQuery<CursorPage<DataQualityExceptionDto>>
{
    public string QueryName => "Migration.ListQualityExceptions";
    public string? TargetEntityType => nameof(DataQualityException);
}
