using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Reporting.CrmIntelligence;

public sealed record AnalyzeCrmActivityLogsQuery(
    string AuditFileName,
    byte[] AuditFileContent,
    DateOnly ActivityStart,
    int ActivityDays,
    DateOnly PlanningStart,
    DateOnly PlanningEnd,
    int LowThreshold = 2,
    string? ScheduleFileName = null,
    byte[]? ScheduleFileContent = null,
    bool PlanCompleteConfirmed = false,
    IReadOnlyList<string>? ExcludedDoneBy = null)
    : IQuery<CrmActivityReportDto>
{
    public string QueryName => "Reporting.AnalyzeCrmActivityLogs";
}

public sealed class AnalyzeCrmActivityLogsValidator : AbstractValidator<AnalyzeCrmActivityLogsQuery>
{
    public AnalyzeCrmActivityLogsValidator()
    {
        RuleFor(x => x.AuditFileName).NotEmpty().MaximumLength(260);
        RuleFor(x => x.AuditFileContent)
            .NotEmpty()
            .Must(b => b.Length <= 25 * 1024 * 1024)
            .WithMessage("Audit export file must not exceed 25 MB.");
        RuleFor(x => x.ActivityDays).InclusiveBetween(1, 366);
        RuleFor(x => x.LowThreshold).InclusiveBetween(1, 1000);
        RuleFor(x => x.PlanningEnd)
            .GreaterThanOrEqualTo(x => x.PlanningStart)
            .WithMessage("The last planning date must be on or after the first planning date.");
        RuleFor(x => x)
            .Must(x => x.PlanningEnd.DayNumber - x.PlanningStart.DayNumber <= 365)
            .WithMessage("Select a planning period of 366 calendar days or less.");
        RuleFor(x => x.ScheduleFileContent)
            .Must(b => b is null || b.Length <= 25 * 1024 * 1024)
            .WithMessage("Optional schedule file must not exceed 25 MB.");
    }
}

public sealed class AnalyzeCrmActivityLogsHandler(ICrmActivityService activityService)
    : IQueryHandler<AnalyzeCrmActivityLogsQuery, CrmActivityReportDto>
{
    public Task<Result<CrmActivityReportDto>> HandleAsync(
        AnalyzeCrmActivityLogsQuery query,
        CancellationToken ct)
    {
        var result = activityService.Analyze(new CrmActivityAnalysisInput(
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
            query.ExcludedDoneBy));
        return Task.FromResult(result);
    }
}
