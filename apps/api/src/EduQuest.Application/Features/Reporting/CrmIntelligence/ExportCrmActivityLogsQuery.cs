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
    string? SelectedPerson = null)
    : IQuery<ReportFileDto>
{
    public string QueryName => "Reporting.AnalyzeCrmActivityLogs";
}

public sealed class ExportCrmActivityLogsValidator : AbstractValidator<ExportCrmActivityLogsQuery>
{
    public ExportCrmActivityLogsValidator()
    {
        RuleFor(x => x.AuditFileName).NotEmpty().MaximumLength(260);
        RuleFor(x => x.AuditFileContent)
            .NotEmpty()
            .Must(b => b.Length <= 25 * 1024 * 1024)
            .WithMessage("Audit export file must not exceed 25 MB.");
        RuleFor(x => x.Format).IsInEnum();
        RuleFor(x => x.ActivityDays).InclusiveBetween(1, 366);
        RuleFor(x => x.LowThreshold).InclusiveBetween(1, 1000);
        RuleFor(x => x.PlanningEnd)
            .GreaterThanOrEqualTo(x => x.PlanningStart)
            .WithMessage("The last planning date must be on or after the first planning date.");
        RuleFor(x => x)
            .Must(x => x.PlanningEnd.DayNumber - x.PlanningStart.DayNumber <= 365)
            .WithMessage("Select a planning period of 366 calendar days or less.");
    }
}

public sealed class ExportCrmActivityLogsHandler(ICrmActivityService activityService)
    : IQueryHandler<ExportCrmActivityLogsQuery, ReportFileDto>
{
    public Task<Result<ReportFileDto>> HandleAsync(
        ExportCrmActivityLogsQuery query,
        CancellationToken ct)
    {
        var result = activityService.Export(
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
                query.SelectedPerson),
            query.Format);
        return Task.FromResult(result);
    }
}
