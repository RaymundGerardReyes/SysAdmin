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
    IReadOnlyList<string>? ExcludedDoneBy = null,
    IReadOnlyList<string>? IncludedDoneBy = null,
    IReadOnlyDictionary<string, string>? ActorPurposes = null,
    bool UseZohoBiginLive = false)
    : IQuery<CrmActivityReportDto>
{
    public string QueryName => "Reporting.AnalyzeCrmActivityLogs";
    public string TargetEntityType => "CrmActivityReport";
    public string TargetEntityId => "*";
}

public sealed class AnalyzeCrmActivityLogsQueryValidator : AbstractValidator<AnalyzeCrmActivityLogsQuery>
{
    public AnalyzeCrmActivityLogsQueryValidator()
    {
        RuleFor(x => x.AuditFileName).NotEmpty().MaximumLength(260).When(x => !x.UseZohoBiginLive);
        RuleFor(x => x.AuditFileContent)
            .NotNull()
            .Must(b => b.Length > 0 && b.Length <= 25 * 1024 * 1024)
            .When(x => !x.UseZohoBiginLive)
            .WithMessage("Audit log export must be non-empty and at most 25 MB.");
        RuleFor(x => x.ActivityDays).InclusiveBetween(1, 366);
        RuleFor(x => x.PlanningEnd)
            .GreaterThanOrEqualTo(x => x.PlanningStart)
            .WithMessage("Planning end date cannot be earlier than Planning start date.");
        RuleFor(x => x.LowThreshold).InclusiveBetween(0, 500);
        RuleFor(x => x.ScheduleFileContent)
            .Must(b => b is null || b.Length <= 25 * 1024 * 1024)
            .WithMessage("Optional schedule export must be at most 25 MB.");
    }
}

public sealed class AnalyzeCrmActivityLogsQueryHandler(ICrmActivityService service)
    : IQueryHandler<AnalyzeCrmActivityLogsQuery, CrmActivityReportDto>
{
    public Task<Result<CrmActivityReportDto>> HandleAsync(
        AnalyzeCrmActivityLogsQuery query,
        CancellationToken ct) =>
        service.AnalyzeAsync(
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
                null,
                query.IncludedDoneBy,
                query.ActorPurposes,
                query.UseZohoBiginLive),
            ct);
}
