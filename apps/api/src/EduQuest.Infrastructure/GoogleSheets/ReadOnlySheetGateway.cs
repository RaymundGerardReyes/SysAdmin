using EduQuest.Application.Abstractions.Sheets;
using Google.Apis.Sheets.v4;
using Google.Apis.Util;
using Microsoft.Extensions.Logging;

namespace EduQuest.Infrastructure.GoogleSheets;

/// <summary>
/// Strictly read-only Google Sheets gateway (Phases 0-6 invariant: zero write methods exist on this gateway and OAuth2 scope is SpreadsheetsReadonly).
/// </summary>
public sealed class ReadOnlySheetGateway(
    GoogleSheetsServiceFactory serviceFactory,
    ILogger<ReadOnlySheetGateway> logger)
    : IReadOnlySheetGateway
{
    public async Task<IReadOnlyList<RawSheetTabPayload>> ReadWorkbookTabsAsync(
        string spreadsheetId,
        IReadOnlyCollection<string>? tabFilter,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(spreadsheetId))
        {
            return [];
        }

        if (!serviceFactory.IsConfigured)
        {
            logger.LogWarning(
                "ReadOnlySheetGateway skipped reading spreadsheet {SpreadsheetId} because Google Sheets credentials are not configured.",
                spreadsheetId);
            return [];
        }

        using var service = await serviceFactory.CreateReadOnlyServiceAsync(ct);

        var spreadsheet = await serviceFactory.ExecuteWithRetryAsync(
            "Spreadsheets.GetMetadata",
            token =>
            {
                var req = service.Spreadsheets.Get(spreadsheetId);
                req.Fields = "sheets.properties.title";
                return req.ExecuteAsync(token);
            },
            ct);

        var availableTitles = (spreadsheet.Sheets ?? [])
            .Select(s => s.Properties?.Title)
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t!)
            .ToList();

        var filterSet = tabFilter is { Count: > 0 }
            ? new HashSet<string>(tabFilter.Where(t => !string.IsNullOrWhiteSpace(t)), StringComparer.OrdinalIgnoreCase)
            : null;

        var matchedTitles = filterSet is null
            ? availableTitles
            : availableTitles.Where(filterSet.Contains).ToList();

        if (matchedTitles.Count == 0)
        {
            return [];
        }

        var ranges = matchedTitles
            .Select(t => $"{EscapeTabTitle(t)}!A1:ZZ")
            .ToList();

        var batchResponse = await serviceFactory.ExecuteWithRetryAsync(
            "Spreadsheets.Values.BatchGet",
            token =>
            {
                var batchReq = service.Spreadsheets.Values.BatchGet(spreadsheetId);
                batchReq.Ranges = new Repeatable<string>(ranges);
                batchReq.ValueRenderOption = SpreadsheetsResource.ValuesResource.BatchGetRequest.ValueRenderOptionEnum.FORMATTEDVALUE;
                batchReq.DateTimeRenderOption = SpreadsheetsResource.ValuesResource.BatchGetRequest.DateTimeRenderOptionEnum.FORMATTEDSTRING;
                return batchReq.ExecuteAsync(token);
            },
            ct);

        var valueRanges = batchResponse.ValueRanges ?? [];
        var results = new List<RawSheetTabPayload>(matchedTitles.Count);

        for (var i = 0; i < matchedTitles.Count; i++)
        {
            var tabName = matchedTitles[i];
            var values = i < valueRanges.Count ? valueRanges[i].Values : null;
            if (values is null || values.Count == 0)
            {
                results.Add(new RawSheetTabPayload(tabName, [], []));
                continue;
            }

            var headers = values[0]
                .Select(c => (c?.ToString() ?? string.Empty).Trim())
                .ToArray();

            var rows = new List<IReadOnlyList<string>>(Math.Max(0, values.Count - 1));
            for (var r = 1; r < values.Count; r++)
            {
                var rawRow = values[r];
                var cells = new string[rawRow.Count];
                var hasAnyValue = false;
                for (var c = 0; c < rawRow.Count; c++)
                {
                    var text = rawRow[c]?.ToString() ?? string.Empty;
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        hasAnyValue = true;
                    }
                    cells[c] = text;
                }

                rows.Add(hasAnyValue ? cells : Array.Empty<string>());
            }

            while (rows.Count > 0 && rows[^1].Count == 0)
            {
                rows.RemoveAt(rows.Count - 1);
            }

            results.Add(new RawSheetTabPayload(tabName, headers, rows));
        }

        return results;
    }

    private static string EscapeTabTitle(string title) =>
        $"'{title.Replace("'", "''", StringComparison.Ordinal)}'";
}
