using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Reporting.CrmIntelligence;

public sealed record ExportUpcomingItinerariesQuery(
    string FileName,
    byte[] FileContent,
    DateOnly StartDate,
    DateOnly EndDate,
    CrmBinaryExportFormat Format,
    IReadOnlyList<string>? ExcludedOwners = null)
    : IQuery<ReportFileDto>
{
    public string QueryName => "Reporting.AnalyzeCrmItineraries";
}

public sealed class ExportUpcomingItinerariesValidator : AbstractValidator<ExportUpcomingItinerariesQuery>
{
    public ExportUpcomingItinerariesValidator()
    {
        RuleFor(x => x.FileName).NotEmpty().MaximumLength(260);
        RuleFor(x => x.FileContent)
            .NotEmpty()
            .Must(b => b.Length <= 25 * 1024 * 1024)
            .WithMessage("Task export file must not exceed 25 MB.");
        RuleFor(x => x.Format).IsInEnum();
        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate)
            .WithMessage("The last itinerary date must be on or after the first itinerary date.");
        RuleFor(x => x)
            .Must(x => x.EndDate.DayNumber - x.StartDate.DayNumber <= 365)
            .WithMessage("Select an itinerary range of 366 calendar days or less.");
    }
}

public sealed class ExportUpcomingItinerariesHandler(ICrmItineraryService itineraryService)
    : IQueryHandler<ExportUpcomingItinerariesQuery, ReportFileDto>
{
    public Task<Result<ReportFileDto>> HandleAsync(
        ExportUpcomingItinerariesQuery query,
        CancellationToken ct)
    {
        var result = itineraryService.Export(
            new UpcomingItinerariesInput(
                query.FileName,
                query.FileContent,
                query.StartDate,
                query.EndDate,
                query.ExcludedOwners),
            query.Format);
        return Task.FromResult(result);
    }
}
