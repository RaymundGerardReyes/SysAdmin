using System.Globalization;
using ClosedXML.Excel;
using EduQuest.Application.Abstractions.Reporting;

namespace EduQuest.Infrastructure.Reporting.Renderers;

public sealed class XlsxReportRenderer : IReportFormatRenderer
{
    public ReportExportFormat Format => ReportExportFormat.Xlsx;
    public string FileExtension => "xlsx";
    public string ContentType => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public byte[] Render(ReportDocument document)
    {
        using var wb = new XLWorkbook();
        BuildSummarySheet(wb, document);
        foreach (var section in document.Sections)
        {
            BuildSectionSheet(wb, section);
        }

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static void BuildSummarySheet(XLWorkbook wb, ReportDocument doc)
    {
        var ws = wb.Worksheets.Add("Executive Summary");
        ws.Cell(1, 1).Value = doc.Title;
        ws.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(14).Font.SetFontColor(XLColor.FromHtml("#0F172A"));
        ws.Cell(2, 1).Value = doc.Subtitle;
        ws.Cell(2, 1).Style.Font.SetFontColor(XLColor.FromHtml("#475569"));
        ws.Cell(3, 1).Value = $"Period: {doc.PeriodLabel} | Generated: {doc.GeneratedAtUtc:yyyy-MM-dd HH:mm} UTC | By: {doc.GeneratedByActorId}";
        ws.Cell(3, 1).Style.Font.SetFontSize(9).Font.SetFontColor(XLColor.FromHtml("#64748B"));

        ws.Cell(5, 1).Value = "Metric";
        ws.Cell(5, 2).Value = "Value";
        ws.Cell(5, 3).Value = "Notes";
        StyleHeaderRow(ws.Range(5, 1, 5, 3));

        var row = 6;
        foreach (var kpi in doc.Kpis)
        {
            ws.Cell(row, 1).Value = kpi.Label;
            ws.Cell(row, 1).Style.Font.SetBold();
            ws.Cell(row, 2).Value = kpi.Value;
            ws.Cell(row, 3).Value = kpi.Detail ?? string.Empty;
            row++;
        }

        ws.Column(1).Width = 28;
        ws.Column(2).Width = 34;
        ws.Column(3).Width = 42;
    }

    private static void BuildSectionSheet(XLWorkbook wb, ReportTableSection section)
    {
        var ws = wb.Worksheets.Add(SanitizeSheetName(wb, section.SheetName));
        var colCount = Math.Max(1, section.Columns.Count);
        var widths = new int[colCount];

        for (var c = 0; c < section.Columns.Count; c++)
        {
            var header = section.Columns[c].Header;
            ws.Cell(1, c + 1).Value = header;
            widths[c] = header.Length;
        }
        StyleHeaderRow(ws.Range(1, 1, 1, colCount));

        for (var r = 0; r < section.Rows.Count; r++)
        {
            var dataRow = section.Rows[r];
            for (var c = 0; c < section.Columns.Count; c++)
            {
                var cell = ws.Cell(r + 2, c + 1);
                var val = c < dataRow.Count ? dataRow[c] : null;
                var kind = section.Columns[c].Kind;
                WriteTypedCell(cell, val, kind);
                var displayLen = CsvReportRenderer.FormatValue(val, kind).Length;
                if (displayLen > widths[c]) widths[c] = displayLen;
            }
        }

        ws.SheetView.FreezeRows(1);
        if (section.Rows.Count > 0)
        {
            ws.Range(1, 1, section.Rows.Count + 1, colCount).SetAutoFilter();
        }

        for (var c = 0; c < colCount; c++)
        {
            ws.Column(c + 1).Width = Math.Clamp(widths[c] + 4, 12, 46);
        }
    }

    private static void WriteTypedCell(IXLCell cell, object? value, ReportColumnKind kind)
    {
        switch (value)
        {
            case null:
                cell.Value = string.Empty;
                break;
            case int i:
                cell.Value = i;
                cell.Style.NumberFormat.Format = "#,##0";
                break;
            case long l:
                cell.Value = l;
                cell.Style.NumberFormat.Format = "#,##0";
                break;
            case decimal d:
                cell.Value = d;
                cell.Style.NumberFormat.Format = "#,##0.00";
                break;
            case DateOnly dt:
                cell.Value = dt.ToDateTime(TimeOnly.MinValue);
                cell.Style.NumberFormat.Format = "yyyy-mm-dd";
                break;
            case DateTimeOffset dto:
                cell.Value = dto.UtcDateTime.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);
                break;
            default:
                cell.Value = CsvReportRenderer.GuardFormulaInjection(value.ToString() ?? string.Empty);
                break;
        }
    }

    private static void StyleHeaderRow(IXLRange range)
    {
        range.Style.Font.SetBold().Font.SetFontColor(XLColor.White);
        range.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#1E3A8A"));
        range.Style.Alignment.SetVertical(XLAlignmentVerticalValues.Center);
    }

    private static string SanitizeSheetName(XLWorkbook wb, string raw)
    {
        var invalid = new[] { ':', '\\', '/', '?', '*', '[', ']' };
        var cleaned = invalid.Aggregate(raw.Trim(), (acc, ch) => acc.Replace(ch, '_'));
        if (string.IsNullOrWhiteSpace(cleaned)) cleaned = "Report";
        if (cleaned.Length > 31) cleaned = cleaned[..31];
        var candidate = cleaned;
        var suffix = 2;
        while (wb.Worksheets.Any(w => string.Equals(w.Name, candidate, StringComparison.OrdinalIgnoreCase)))
        {
            var tag = $"_{suffix++}";
            candidate = cleaned[..Math.Min(cleaned.Length, 31 - tag.Length)] + tag;
        }
        return candidate;
    }
}
