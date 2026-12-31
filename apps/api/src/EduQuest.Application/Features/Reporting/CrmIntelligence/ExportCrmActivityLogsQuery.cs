using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Reporting.CrmIntelligence;

public sealed record ExportCrmActivityLogsQuery(
    string AuditFileName,
    byte[] AuditFileContent,
    DateOnly ActivityStart,
    int ActivityDays,
    DateOnly PlanningStart,
    DateOnly PlanningEnd,
    CrmBinaryExportFormat Format,
    int LowThreshold = 2,
    string? ScheduleFileName = null,
    byte[]? ScheduleFileContent = null,
    bool PlanCompleteConfirmed = false,
    IReadOnlyList<string>? ExcludedDoneBy = null,
    string? SelectedPerson = null,
    IReadOnlyList<string>? IncludedDoneBy = null,
    IReadOnlyDictionary<string, string>? ActorPurposes = null,
    bool UseZohoBiginLive = false)
    : IQuery<ReportFileDto>
{
    public string QueryName => "Reporting.AnalyzeCrmActivityLogs";
    public string TargetEntityType => "CrmActivityReport";
    public string TargetEntityId => "*";
}

public sealed class ExportCrmActivityLogsQueryValidator : AbstractValidator<ExportCrmActivityLogsQuery>
{
    public ExportCrmActivityLogsQueryValidator()
    {
        RuleFor(x => x.AuditFileName).NotEmpty().MaximumLength(260).When(x => !x.UseZohoBiginLive);
        RuleFor(x => x.AuditFileContent)
            .NotNull()
            .Must(b => b.Length > 0 && b.Length <= 25 * 1024 * 1024)
            .When(x => !x.UseZohoBiginLive)
            .WithMessage("Audit log export must be non-empty and at most 25 MB.");
        RuleFor(x => x.ActivityDays).InclusiveBetween(1, 366);
        RuleFor(x => x.PlanningEnd).GreaterThanOrEqualTo(x => x.PlanningStart);
        RuleFor(x => x.LowThreshold).InclusiveBetween(0, 500);
        RuleFor(x => x.Format).IsInEnum();
        RuleFor(x => x.SelectedPerson).MaximumLength(160);
    }
}

public sealed class ExportCrmActivityLogsQueryHandler(ICrmActivityService service)
    : IQueryHandler<ExportCrmActivityLogsQuery, ReportFileDto>
{
    public Task<Result<ReportFileDto>> HandleAsync(
        ExportCrmActivityLogsQuery query,
        CancellationToken ct) =>
        service.ExportAsync(
            new CrmActivityAnalysisInput(
                query.AuditFileName,
                query.AuditFileContent,
                query.ActivityStart,
                query.ActivityDays,
                query.PlanningStart,
                query.PlanningEnd,
                query.LowThreshold,
                query.ScheduleFileName,
                query.ScheduleFileContent,
                query.PlanCompleteConfirmed,
                query.ExcludedDoneBy,
                query.SelectedPerson,
                query.IncludedDoneBy,
                query.ActorPurposes,
                query.UseZohoBiginLive),
            query.Format,
            ct);
}
