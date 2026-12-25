using System.Globalization;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Domain.Billing.Subscriptions;
using Google.Apis.Sheets.v4.Data;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.GoogleSheets.Reporting;

public sealed class BatchedReportingSheetExporter(
    ISubscriptionRepository subscriptionRepository,
    GoogleSheetsServiceFactory serviceFactory,
    IOptions<GoogleSheetsOptions> options,
    TimeProvider timeProvider,
    ILogger<BatchedReportingSheetExporter> logger)
    : IReportingSheetExporter
{
    private const int BatchChunkSize = 2000;

    public async Task<ReportingExportBatchResult> ExportSummaryAsync(
        string reportKey,
        string? targetSpreadsheetId,
        bool dryRun,
        CancellationToken ct)
    {
        var canonicalKey = string.IsNullOrWhiteSpace(reportKey) ? "SubscriptionDueSummary" : reportKey.Trim();
        if (!string.Equals(canonicalKey, "SubscriptionDueSummary", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Unsupported reporting export key '{canonicalKey}'.");
        }

        var utcNow = timeProvider.GetUtcNow();
        var today = DateOnly.FromDateTime(utcNow.UtcDateTime);
        var summaries = await subscriptionRepository.ListDueSummariesAsync(null, SubscriptionStatus.Active, today, ct);

        var effectiveSpreadsheetId = !string.IsNullOrWhiteSpace(targetSpreadsheetId)
            ? targetSpreadsheetId.Trim()
            : options.Value.ReportingSpreadsheetId?.Trim();

        if (dryRun)
        {
            return new ReportingExportBatchResult(
                ReportKey: canonicalKey,
                ExportedRowCount: summaries.Count,
                ExportedAtUtc: utcNow,
                IsDryRun: true);
        }

        if (string.IsNullOrWhiteSpace(effectiveSpreadsheetId))
        {
            throw new InvalidOperationException($"Live reporting export '{canonicalKey}' requires a targetSpreadsheetId or ReportingSpreadsheetId.");
        }

        if (!serviceFactory.IsConfigured)
        {
            throw new InvalidOperationException($"Live reporting export '{canonicalKey}' cannot execute because Google Sheets credentials are not configured.");
        }

        var tabName = NormalizeTabName(reportKey);
        var escapedTab = $"'{tabName.Replace("'", "''", StringComparison.Ordinal)}'";

        using var service = await serviceFactory.CreateReadWriteServiceAsync(ct);

        var metadata = await serviceFactory.ExecuteWithRetryAsync(
            "Reporting.GetMetadata",
            token =>
            {
                var req = service.Spreadsheets.Get(effectiveSpreadsheetId);
                req.Fields = "sheets.properties.title";
                return req.ExecuteAsync(token);
            },
            ct);

        var tabExists = (metadata.Sheets ?? [])
            .Any(s => string.Equals(s.Properties?.Title, tabName, StringComparison.OrdinalIgnoreCase));

        if (!tabExists)
        {
            await serviceFactory.ExecuteWithRetryAsync(
                "Reporting.CreateTab",
                token => service.Spreadsheets.BatchUpdate(
                    new BatchUpdateSpreadsheetRequest
                    {
                        Requests =
                        [
                            new Request
                            {
                                AddSheet = new AddSheetRequest
                                {
                                    Properties = new SheetProperties { Title = tabName }
                                }
                            }
                        ]
                    },
                    effectiveSpreadsheetId).ExecuteAsync(token),
                ct);
        }

        await serviceFactory.ExecuteWithRetryAsync(
            "Reporting.ClearTab",
            token => service.Spreadsheets.Values.Clear(
                new ClearValuesRequest(),
                effectiveSpreadsheetId,
                $"{escapedTab}!A1:K").ExecuteAsync(token),
            ct);

        var allRows = new List<IList<object>>(summaries.Count + 1)
        {
            new object[]
            {
                "SubscriptionBusinessId",
                "ServiceName",
                "PlanName",
                "Cycle",
                "ExpectedAmount",
                "CurrencyCode",
                "SubscriptionStatus",
                "VerificationStatus",
                "VerifiedNextDueDate",
                "CalculatedDueStatus",
                "ExportedAtUtc"
            }
        };

        var exportedAtIso = utcNow.ToString("O", CultureInfo.InvariantCulture);
        foreach (var item in summaries)
        {
            allRows.Add(new object[]
            {
                item.BusinessId,
                item.ServiceName,
                item.PlanName,
                item.Cycle,
                item.ExpectedAmount.ToString("F2", CultureInfo.InvariantCulture),
                item.CurrencyCode,
                item.SubscriptionStatus,
                item.VerificationStatus,
                item.VerifiedNextDueDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty,
                item.CalculatedDueStatus,
                exportedAtIso
            });
        }

        var valueRanges = new List<ValueRange>();
        for (var offset = 0; offset < allRows.Count; offset += BatchChunkSize)
        {
            var chunk = allRows.Skip(offset).Take(BatchChunkSize).ToList();
            var startRow = offset + 1;
            var endRow = offset + chunk.Count;
            valueRanges.Add(new ValueRange
            {
                Range = $"{escapedTab}!A{startRow}:K{endRow}",
                Values = chunk
            });
        }

        await serviceFactory.ExecuteWithRetryAsync(
            "Reporting.BatchUpdateValues",
            token => service.Spreadsheets.Values.BatchUpdate(
                new BatchUpdateValuesRequest
                {
                    ValueInputOption = "RAW",
                    Data = valueRanges
                },
                effectiveSpreadsheetId).ExecuteAsync(token),
            ct);

        logger.LogInformation(
            "Exported {RowCount} summary rows for report {ReportKey} to Google Sheet {SpreadsheetId} ({TabName}).",
            summaries.Count,
            reportKey,
            effectiveSpreadsheetId,
            tabName);

        return new ReportingExportBatchResult(
            ReportKey: reportKey,
            ExportedRowCount: summaries.Count,
            ExportedAtUtc: utcNow,
            IsDryRun: false);
    }

    private static string NormalizeTabName(string reportKey)
    {
        var raw = string.IsNullOrWhiteSpace(reportKey) ? "SubscriptionDueSummary" : reportKey.Trim();
        var invalid = new[] { ":", "\\", "/", "?", "*", "[", "]" };
        foreach (var ch in invalid)
        {
            raw = raw.Replace(ch, "_", StringComparison.Ordinal);
        }

        return raw.Length > 100 ? raw[..100] : raw;
    }
}
