using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Domain.Common;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.Reporting.CrmIntelligence;

public sealed class CrmItineraryService(
    IOptions<CrmIntelligenceOptions> options,
    TimeProvider timeProvider,
    CrmDirectoryMatcher? directoryMatcher = null)
    : ICrmItineraryService
{
    public Result<UpcomingItinerariesReportDto> Analyze(UpcomingItinerariesInput input)
    {
        var opts = options.Value;
        return UpcomingItinerariesEngine.Analyze(
            input,
            opts.ExcludedActors,
            timeProvider.GetUtcNow(),
            Math.Max(1_000, opts.MaxRows));
    }

    public async Task<Result<UpcomingItinerariesReportDto>> AnalyzeAsync(UpcomingItinerariesInput input, CancellationToken ct)
    {
        var result = Analyze(input);
        if (result.IsFailure || directoryMatcher is null) return result;
        var enriched = await directoryMatcher.EnrichActorsAsync(result.Value.DiscoveredActors, ct);
        return result.Value with { DiscoveredActors = enriched };
    }

    public Result<ReportFileDto> Export(UpcomingItinerariesInput input, CrmBinaryExportFormat format)
    {
        var analysis = Analyze(input);
        if (analysis.IsFailure) return analysis.Error;

        var report = analysis.Value;
        var safeWindow = $"{report.StartDate:yyyy-MM-dd}_to_{report.EndDate:yyyy-MM-dd}";

        return format switch
        {
            CrmBinaryExportFormat.Xlsx => new ReportFileDto(
                FileName: $"EduQuest_Upcoming_Itineraries_{safeWindow}.xlsx",
                ContentType: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                Content: UpcomingItinerariesXlsxRenderer.Render(report),
                PrimaryRowCount: report.UpcomingPlansCount),
            CrmBinaryExportFormat.Pdf => new ReportFileDto(
                FileName: $"EduQuest_Upcoming_Itineraries_{safeWindow}.pdf",
                ContentType: "application/pdf",
                Content: UpcomingItinerariesPdfRenderer.Render(report),
                PrimaryRowCount: report.UpcomingPlansCount),
            CrmBinaryExportFormat.Csv => new ReportFileDto(
                FileName: $"EduQuest_Upcoming_Itineraries_{safeWindow}.csv",
                ContentType: "text/csv; charset=utf-8",
                Content: CrmCsvRenderer.RenderItineraries(report),
                PrimaryRowCount: report.UpcomingPlansCount),
            _ => Error.Validation("CRM_EXPORT_FORMAT_INVALID", "Supported export formats are xlsx, csv, and pdf.")
        };
    }
}

public sealed class CrmActivityService(
    IOptions<CrmIntelligenceOptions> options,
    TimeProvider timeProvider,
    CrmDirectoryMatcher? directoryMatcher = null)
    : ICrmActivityService
{
    public Result<CrmActivityReportDto> Analyze(CrmActivityAnalysisInput input)
    {
        var opts = options.Value;
        return CrmActivityEngine.Analyze(
            input,
            opts.ExcludedActors,
            timeProvider.GetUtcNow(),
            Math.Max(1_000, opts.MaxRows));
    }

    public async Task<Result<CrmActivityReportDto>> AnalyzeAsync(CrmActivityAnalysisInput input, CancellationToken ct)
    {
        var result = Analyze(input);
        if (result.IsFailure || directoryMatcher is null) return result;
        var enriched = await directoryMatcher.EnrichActorsAsync(result.Value.DiscoveredActors, ct);
        return result.Value with { DiscoveredActors = enriched };
    }

    public Result<ReportFileDto> Export(CrmActivityAnalysisInput input, CrmBinaryExportFormat format)
    {
        var analysis = Analyze(input);
        if (analysis.IsFailure) return analysis.Error;

        var report = analysis.Value;
        if (!string.IsNullOrWhiteSpace(input.SelectedPerson) &&
            !report.Actors.Any(a => string.Equals(a.PersonName, input.SelectedPerson.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            return Error.NotFound("CRM_ACTOR_NOT_FOUND", $"Done By actor '{input.SelectedPerson}' was not found in the analyzed report.");
        }

        var safeWindow = $"{report.ActivityStart:yyyy-MM-dd}_to_{report.ActivityEnd:yyyy-MM-dd}";
        var personSlug = string.IsNullOrWhiteSpace(input.SelectedPerson)
            ? string.Empty
            : "_" + SanitizeFileSlug(input.SelectedPerson);

        return format switch
        {
            CrmBinaryExportFormat.Xlsx => new ReportFileDto(
                FileName: $"EduQuest_Activity_Logs_{safeWindow}.xlsx",
                ContentType: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                Content: CrmActivityXlsxRenderer.Render(report),
                PrimaryRowCount: report.PeriodLoggedActionsCount),
            CrmBinaryExportFormat.Pdf => new ReportFileDto(
                FileName: $"EduQuest_Activity_Dashboard{personSlug}_{safeWindow}.pdf",
                ContentType: "application/pdf",
                Content: CrmActivityPdfRenderer.Render(report, input.SelectedPerson),
                PrimaryRowCount: report.PeriodLoggedActionsCount),
            CrmBinaryExportFormat.Csv => new ReportFileDto(
                FileName: $"EduQuest_Activity_Summary{personSlug}_{safeWindow}.csv",
                ContentType: "text/csv; charset=utf-8",
                Content: CrmCsvRenderer.RenderActivitySummary(report),
                PrimaryRowCount: report.Actors.Count),
            _ => Error.Validation("CRM_EXPORT_FORMAT_INVALID", "Supported export formats are xlsx, csv, and pdf.")
        };
    }

    private static string SanitizeFileSlug(string raw)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(raw.Trim().Select(ch => invalid.Contains(ch) || char.IsWhiteSpace(ch) ? '_' : ch).ToArray());
        return string.IsNullOrWhiteSpace(cleaned) ? "Person" : cleaned;
    }
}
