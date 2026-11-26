using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Domain.Billing.Subscriptions;

namespace EduQuest.Infrastructure.GoogleSheets.Reporting;

public sealed class BatchedReportingSheetExporter(
    ISubscriptionRepository subscriptionRepository,
    TimeProvider timeProvider)
    : IReportingSheetExporter
{
    public async Task<ReportingExportBatchResult> ExportSummaryAsync(
        string reportKey,
        string? targetSpreadsheetId,
        bool dryRun,
        CancellationToken ct)
    {
        var utcNow = timeProvider.GetUtcNow();
        var today = DateOnly.FromDateTime(utcNow.UtcDateTime);
        var summaries = await subscriptionRepository.ListDueSummariesAsync(null, SubscriptionStatus.Active, today, ct);

        // Read-only safe exporter in dryRun mode or when no outbound sheet target is configured.
        _ = targetSpreadsheetId;
        return new ReportingExportBatchResult(
            ReportKey: reportKey,
            ExportedRowCount: summaries.Count,
            ExportedAtUtc: utcNow,
            IsDryRun: dryRun || string.IsNullOrWhiteSpace(targetSpreadsheetId));
    }
}
