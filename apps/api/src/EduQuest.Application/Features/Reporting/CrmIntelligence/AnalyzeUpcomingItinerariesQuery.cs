using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Reporting.CrmIntelligence;

public sealed record AnalyzeUpcomingItinerariesQuery(
    string FileName,
    byte[] FileContent,
    DateOnly StartDate,
    DateOnly EndDate,
    IReadOnlyList<string>? ExcludedOwners = null,
    IReadOnlyList<string>? IncludedOwners = null,
    IReadOnlyDictionary<string, string>? ActorPurposes = null,
    bool UseZohoBiginLive = false)
    : IQuery<UpcomingItinerariesReportDto>
{
    public string QueryName => "Reporting.AnalyzeCrmItineraries";
    public string TargetEntityType => "CrmItineraryReport";
    public string TargetEntityId => "*";
}

public sealed class AnalyzeUpcomingItinerariesQueryValidator : AbstractValidator<AnalyzeUpcomingItinerariesQuery>
{
    public AnalyzeUpcomingItinerariesQueryValidator()
    {
        RuleFor(x => x.FileName).NotEmpty().MaximumLength(260).When(x => !x.UseZohoBiginLive);
        RuleFor(x => x.FileContent)
            .NotNull()
            .Must(b => b.Length > 0 && b.Length <= 25 * 1024 * 1024)
            .When(x => !x.UseZohoBiginLive)
            .WithMessage("Uploaded CRM file must be non-empty and at most 25 MB.");
        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate)
            .WithMessage("End date cannot be earlier than Start date.");
    }
}

public sealed class AnalyzeUpcomingItinerariesQueryHandler(ICrmItineraryService service)
    : IQueryHandler<AnalyzeUpcomingItinerariesQuery, UpcomingItinerariesReportDto>
{
    public Task<Result<UpcomingItinerariesReportDto>> HandleAsync(
        AnalyzeUpcomingItinerariesQuery query,
        CancellationToken ct) =>
        service.AnalyzeAsync(
            new UpcomingItinerariesInput(
                query.FileName,
                query.FileContent,
                query.StartDate,
                query.EndDate,
                query.ExcludedOwners,
                query.IncludedOwners,
                query.ActorPurposes,
                query.UseZohoBiginLive),
            ct);
}
