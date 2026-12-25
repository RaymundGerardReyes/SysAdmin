using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using EduQuest.Domain.Common;

namespace EduQuest.Infrastructure.Reporting.CrmIntelligence;

internal sealed record CrmTabularSheet(
    string SourceLabel,
    IReadOnlyList<IReadOnlyList<string>> Rows);

/// <summary>
/// Reads Bigin/CRM exports from either .xlsx workbooks (recovering Excel formula-coerced text)
/// or raw RFC-4180 UTF-8 / UTF-16 CSV bytes without modifying source data.
/// </summary>
internal static class CrmTabularFileReader
{
    public static Result<CrmTabularSheet> Read(string fileName, byte[] content, int maxRows = 200_000)
    {
        if (content is null || content.Length == 0)
        {
            return Error.Validation("CRM_FILE_EMPTY", "The uploaded CRM export file is empty.");
        }

        var safeName = Path.GetFileName(string.IsNullOrWhiteSpace(fileName) ? "export.csv" : fileName.Trim());
        var isXlsx = IsZipMagic(content) || safeName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase);

        return isXlsx
            ? ReadXlsx(safeName, content, maxRows)
            : ReadCsv(safeName, content, maxRows);
    }

    private static bool IsZipMagic(byte[] b) =>
        b.Length >= 4 && b[0] == 0x50 && b[1] == 0x4B && b[2] == 0x03 && b[3] == 0x04;

    private static Result<CrmTabularSheet> ReadXlsx(string fileName, byte[] content, int maxRows)
    {
        try
        {
            using var ms = new MemoryStream(content, writable: false);
            using var wb = new XLWorkbook(ms);
            var ws = wb.Worksheets.FirstOrDefault(w => w.RangeUsed() is not null) ?? wb.Worksheets.FirstOrDefault();
            if (ws is null)
            {
                return Error.Validation("CRM_WORKBOOK_EMPTY", "The uploaded Excel workbook contains no worksheets.");
            }

            var used = ws.RangeUsed();
            if (used is null)
            {
                return Error.Validation("CRM_WORKSHEET_EMPTY", $"Worksheet '{ws.Name}' contains no rows.");
            }

            var lastRow = used.LastRow().RowNumber();
            var lastCol = Math.Min(used.LastColumn().ColumnNumber(), 80);
            if (lastRow > maxRows + 100)
            {
                return Error.Validation("CRM_ROW_LIMIT_EXCEEDED", $"Worksheet exceeds the {maxRows:N0}-row safety limit.");
            }

            var rows = new List<IReadOnlyList<string>>(lastRow);
            for (var r = 1; r <= lastRow; r++)
            {
                var row = new string[lastCol];
                for (var c = 1; c <= lastCol; c++)
                {
                    row[c - 1] = ReadCellText(ws.Cell(r, c));
                }
                rows.Add(row);
            }

            return new CrmTabularSheet($"[{fileName}] {ws.Name}", rows);
        }
        catch (Exception ex)
        {
            return Error.Validation("CRM_XLSX_READ_FAILED", $"Could not read Excel file '{fileName}': {ex.Message}");
        }
    }

    private static string ReadCellText(IXLCell cell)
    {
        if (cell.IsEmpty()) return string.Empty;

        if (cell.DataType == XLDataType.Error)
        {
            // Recover CSV text that Excel coerced into a leading '=' expression (e.g., "-John" -> "=-John" -> #NAME?)
            var formula = cell.FormulaA1;
            if (!string.IsNullOrWhiteSpace(formula))
            {
                return formula.TrimStart('=');
            }
            return string.Empty;
        }

        if (cell.DataType == XLDataType.DateTime)
        {
            var dt = cell.GetDateTime();
            return dt.TimeOfDay == TimeSpan.Zero
                ? dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : dt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        }

        return cell.GetFormattedString().Trim();
    }

    private static Result<CrmTabularSheet> ReadCsv(string fileName, byte[] content, int maxRows)
    {
        var text = DecodeText(content);
        if (string.IsNullOrWhiteSpace(text))
        {
            return Error.Validation("CRM_CSV_EMPTY", "The uploaded CSV file contains no text.");
        }

        var rows = new List<IReadOnlyList<string>>();
        var fields = new List<string>();
        var sb = new StringBuilder();
        var inQuotes = false;
        var afterQuote = false;
        var atStart = true;

        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (inQuotes)
            {
                if (ch == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        sb.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                        afterQuote = true;
                    }
                }
                else
                {
                    sb.Append(ch);
                }
            }
            else
            {
                switch (ch)
                {
                    case '"' when atStart && !afterQuote:
                        inQuotes = true;
                        atStart = false;
                        break;
                    case ',':
                        fields.Add(sb.ToString());
                        sb.Clear();
                        atStart = true;
                        afterQuote = false;
                        break;
                    case '\r':
                    case '\n':
                        fields.Add(sb.ToString());
                        sb.Clear();
                        PushCsvRow(rows, fields);
                        fields = [];
                        atStart = true;
                        afterQuote = false;
                        if (ch == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                        if (rows.Count > maxRows + 25)
                        {
                            return Error.Validation("CRM_ROW_LIMIT_EXCEEDED", $"CSV exceeds the {maxRows:N0}-record safety limit.");
                        }
                        break;
                    default:
                        sb.Append(ch);
                        atStart = false;
                        break;
                }
            }
        }

        if (inQuotes)
        {
            return Error.Validation("CRM_CSV_MALFORMED", "Unclosed quoted field at end of CSV file.");
        }

        if (fields.Count > 0 || sb.Length > 0 || afterQuote)
        {
            fields.Add(sb.ToString());
            PushCsvRow(rows, fields);
        }

        return new CrmTabularSheet(fileName, rows);
    }

    private static void PushCsvRow(List<IReadOnlyList<string>> rows, List<string> fields)
    {
        if (fields.Count == 1 && string.IsNullOrWhiteSpace(fields[0])) return;
        rows.Add(fields.ToArray());
    }

    private static string DecodeText(byte[] b)
    {
        if (b.Length >= 2 && b[0] == 0xFF && b[1] == 0xFE)
            return Encoding.Unicode.GetString(b, 2, b.Length - 2);
        if (b.Length >= 2 && b[0] == 0xFE && b[1] == 0xFF)
            return Encoding.BigEndianUnicode.GetString(b, 2, b.Length - 2);
        if (b.Length >= 3 && b[0] == 0xEF && b[1] == 0xBB && b[2] == 0xBF)
            return Encoding.UTF8.GetString(b, 3, b.Length - 3);
        return Encoding.UTF8.GetString(b);
    }
}
