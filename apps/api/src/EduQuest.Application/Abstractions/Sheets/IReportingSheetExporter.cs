namespace EduQuest.Application.Abstractions.Sheets;

public sealed record ReportingExportBatchResult(
    string ReportKey,
    int ExportedRowCount,
    DateTimeOffset ExportedAtUtc,
    bool IsDryRun);

public interface IReportingSheetExporter
{
    Task<ReportingExportBatchResult> ExportSummaryAsync(
        string reportKey,
        string? targetSpreadsheetId,
        bool dryRun,
        CancellationToken ct);
}
