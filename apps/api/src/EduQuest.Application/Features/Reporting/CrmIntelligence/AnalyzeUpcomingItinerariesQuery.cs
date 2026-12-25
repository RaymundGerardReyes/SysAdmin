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
    IReadOnlyList<string>? ExcludedOwners = null)
    : IQuery<UpcomingItinerariesReportDto>
{
    public string QueryName => "Reporting.AnalyzeCrmItineraries";
}

public sealed class AnalyzeUpcomingItinerariesValidator : AbstractValidator<AnalyzeUpcomingItinerariesQuery>
{
    public AnalyzeUpcomingItinerariesValidator()
    {
        RuleFor(x => x.FileName).NotEmpty().MaximumLength(260);
        RuleFor(x => x.FileContent)
            .NotEmpty()
            .Must(b => b.Length <= 25 * 1024 * 1024)
            .WithMessage("Task export file must not exceed 25 MB.");
        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate)
            .WithMessage("The last itinerary date must be on or after the first itinerary date.");
        RuleFor(x => x)
            .Must(x => x.EndDate.DayNumber - x.StartDate.DayNumber <= 365)
            .WithMessage("Select an itinerary range of 366 calendar days or less.");
    }
}

public sealed class AnalyzeUpcomingItinerariesHandler(ICrmItineraryService itineraryService)
    : IQueryHandler<AnalyzeUpcomingItinerariesQuery, UpcomingItinerariesReportDto>
{
    public Task<Result<UpcomingItinerariesReportDto>> HandleAsync(
        AnalyzeUpcomingItinerariesQuery query,
        CancellationToken ct)
    {
        var result = itineraryService.Analyze(new UpcomingItinerariesInput(
            query.FileName,
            query.FileContent,
            query.StartDate,
            query.EndDate,
            query.ExcludedOwners));
        return Task.FromResult(result);
    }
}
