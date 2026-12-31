using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Domain.Common;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.Reporting.CrmIntelligence;

public sealed class CrmItineraryService(
    IOptions<CrmIntelligenceOptions> options,
    TimeProvider timeProvider,
    CrmDirectoryMatcher? directoryMatcher = null,
    IZohoBiginCrmDataSource? biginDataSource = null)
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
        var result = await AnalyzeCoreAsync(input, ct);
        if (result.IsFailure || directoryMatcher is null) return result;
        var enriched = await directoryMatcher.EnrichActorsAsync(result.Value.DiscoveredActors, ct);
        return result.Value with { DiscoveredActors = enriched };
    }

    public Result<ReportFileDto> Export(UpcomingItinerariesInput input, CrmBinaryExportFormat format)
    {
        var analysis = Analyze(input);
        return analysis.IsFailure ? analysis.Error : RenderExport(analysis.Value, format);
    }

    public async Task<Result<ReportFileDto>> ExportAsync(UpcomingItinerariesInput input, CrmBinaryExportFormat format, CancellationToken ct)
    {
        var analysis = await AnalyzeCoreAsync(input, ct);
        return analysis.IsFailure ? analysis.Error : RenderExport(analysis.Value, format);
    }

    private async Task<Result<UpcomingItinerariesReportDto>> AnalyzeCoreAsync(UpcomingItinerariesInput input, CancellationToken ct)
    {
        if (!input.UseZohoBiginLive) return Analyze(input);
        if (biginDataSource is null)
            return Error.Validation("ZBIGIN_UNAVAILABLE", "Zoho Bigin live data source is not registered.");

        var sheetRes = await biginDataSource.BuildTasksSheetAsync(ct);
        if (sheetRes.IsFailure) return sheetRes.Error;

        var sheet = new CrmTabularSheet(sheetRes.Value.SourceLabel, sheetRes.Value.Rows);
        return UpcomingItinerariesEngine.AnalyzeSheet(sheet, input, options.Value.ExcludedActors, timeProvider.GetUtcNow());
    }

    private static Result<ReportFileDto> RenderExport(UpcomingItinerariesReportDto report, CrmBinaryExportFormat format)
    {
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
    CrmDirectoryMatcher? directoryMatcher = null,
    IZohoBiginCrmDataSource? biginDataSource = null)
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
        var result = await AnalyzeCoreAsync(input, ct);
        if (result.IsFailure || directoryMatcher is null) return result;
        var enriched = await directoryMatcher.EnrichActorsAsync(result.Value.DiscoveredActors, ct);
        return result.Value with { DiscoveredActors = enriched };
    }

    public Result<ReportFileDto> Export(CrmActivityAnalysisInput input, CrmBinaryExportFormat format)
    {
        var analysis = Analyze(input);
        return analysis.IsFailure ? analysis.Error : RenderExport(analysis.Value, input.SelectedPerson, format);
    }

    public async Task<Result<ReportFileDto>> ExportAsync(CrmActivityAnalysisInput input, CrmBinaryExportFormat format, CancellationToken ct)
    {
        var analysis = await AnalyzeCoreAsync(input, ct);
        return analysis.IsFailure ? analysis.Error : RenderExport(analysis.Value, input.SelectedPerson, format);
    }

    private async Task<Result<CrmActivityReportDto>> AnalyzeCoreAsync(CrmActivityAnalysisInput input, CancellationToken ct)
    {
        if (!input.UseZohoBiginLive) return Analyze(input);
        if (biginDataSource is null)
            return Error.Validation("ZBIGIN_UNAVAILABLE", "Zoho Bigin live data source is not registered.");

        var actEnd = input.ActivityStart.AddDays(input.ActivityDays - 1);
        var auditRes = await biginDataSource.BuildAuditSheetAsync(input.ActivityStart, actEnd, ct);
        if (auditRes.IsFailure) return auditRes.Error;

        var schedRes = await biginDataSource.BuildScheduleSheetAsync(input.PlanningStart, input.PlanningEnd, ct);
        CrmTabularSheet? schedSheet = schedRes.IsSuccess && schedRes.Value is not null
            ? new CrmTabularSheet(schedRes.Value.SourceLabel, schedRes.Value.Rows)
            : null;

        var effectiveInput = schedSheet is not null ? input with { PlanCompleteConfirmed = true } : input;
        var auditSheet = new CrmTabularSheet(auditRes.Value.SourceLabel, auditRes.Value.Rows);
        return CrmActivityEngine.AnalyzeSheets(auditSheet, schedSheet, effectiveInput, options.Value.ExcludedActors, timeProvider.GetUtcNow());
    }

    private static Result<ReportFileDto> RenderExport(CrmActivityReportDto report, string? selectedPerson, CrmBinaryExportFormat format)
    {
        if (!string.IsNullOrWhiteSpace(selectedPerson) &&
            !report.Actors.Any(a => string.Equals(a.PersonName, selectedPerson.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            return Error.NotFound("CRM_ACTOR_NOT_FOUND", $"Done By actor '{selectedPerson}' was not found in the analyzed report.");
        }

        var safeWindow = $"{report.ActivityStart:yyyy-MM-dd}_to_{report.ActivityEnd:yyyy-MM-dd}";
        var personSlug = string.IsNullOrWhiteSpace(selectedPerson) ? string.Empty : "_" + SanitizeFileSlug(selectedPerson);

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
                Content: CrmActivityPdfRenderer.Render(report, selectedPerson),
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
