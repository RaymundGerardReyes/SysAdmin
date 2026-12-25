using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using EduQuest.Application.Abstractions.Reporting;

namespace EduQuest.Infrastructure.Reporting.Renderers;

public sealed class DocxReportRenderer : IReportFormatRenderer
{
    public ReportExportFormat Format => ReportExportFormat.Docx;
    public string FileExtension => "docx";
    public string ContentType => "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

    public byte[] Render(ReportDocument document)
    {
        using var ms = new MemoryStream();
        using (var wordDoc = WordprocessingDocument.Create(ms, WordprocessingDocumentType.Document, true))
        {
            var mainPart = wordDoc.AddMainDocumentPart();
            var body = new Body();

            body.Append(CreateParagraph(document.Title, bold: true, fontSizeHalfPts: "32", colorHex: "1E3A8A", spaceAfter: "80"));
            body.Append(CreateParagraph(document.Subtitle, bold: false, fontSizeHalfPts: "20", colorHex: "475569", spaceAfter: "60"));
            body.Append(CreateParagraph(
                $"Period: {document.PeriodLabel}   |   Generated: {document.GeneratedAtUtc.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture)}   |   Actor: {document.GeneratedByActorId}",
                bold: false, fontSizeHalfPts: "18", colorHex: "64748B", spaceAfter: "180"));

            if (document.Kpis.Count > 0)
            {
                body.Append(CreateParagraph("Executive Summary", bold: true, fontSizeHalfPts: "24", colorHex: "0F172A", spaceAfter: "80"));
                body.Append(CreateKpiTable(document.Kpis));
                body.Append(CreateParagraph(string.Empty, false, "16", "0F172A", "120"));
            }

            foreach (var section in document.Sections)
            {
                body.Append(CreateParagraph(section.Title, bold: true, fontSizeHalfPts: "24", colorHex: "1E293B", spaceAfter: "80"));
                if (section.Rows.Count == 0)
                {
                    body.Append(CreateParagraph("No matching records for the selected filters.", false, "18", "64748B", "140"));
                }
                else
                {
                    body.Append(CreateDataTable(section));
                    body.Append(CreateParagraph(string.Empty, false, "16", "0F172A", "140"));
                }
            }

            body.Append(new SectionProperties(
                new PageSize { Width = 16838U, Height = 11906U, Orient = PageOrientationValues.Landscape },
                new PageMargin { Top = 720, Bottom = 720, Left = 720U, Right = 720U }));

            mainPart.Document = new Document(body);
            mainPart.Document.Save();
        }

        return ms.ToArray();
    }

    private static Table CreateKpiTable(IReadOnlyList<ReportKpiItem> kpis)
    {
        var table = CreateBorderedTable();
        table.Append(CreateRow(["Metric", "Value", "Notes"], isHeader: true, shadeHex: "1E3A8A"));
        for (var i = 0; i < kpis.Count; i++)
        {
            var k = kpis[i];
            table.Append(CreateRow([k.Label, k.Value, k.Detail ?? string.Empty], isHeader: false, shadeHex: i % 2 == 1 ? "F8FAFC" : null));
        }
        return table;
    }

    private static Table CreateDataTable(ReportTableSection section)
    {
        var table = CreateBorderedTable();
        table.Append(CreateRow(section.Columns.Select(c => c.Header), isHeader: true, shadeHex: "1E3A8A"));
        for (var r = 0; r < section.Rows.Count; r++)
        {
            var values = section.Columns.Select((col, c) =>
                c < section.Rows[r].Count ? CsvReportRenderer.FormatValue(section.Rows[r][c], col.Kind) : string.Empty);
            table.Append(CreateRow(values, isHeader: false, shadeHex: r % 2 == 1 ? "F8FAFC" : null));
        }
        return table;
    }

    private static Table CreateBorderedTable()
    {
        var border = new TopBorder { Val = BorderValues.Single, Color = "CBD5E1", Size = 4 };
        var borders = new TableBorders(
            (TopBorder)border.CloneNode(true),
            new BottomBorder { Val = BorderValues.Single, Color = "CBD5E1", Size = 4 },
            new LeftBorder { Val = BorderValues.Single, Color = "CBD5E1", Size = 4 },
            new RightBorder { Val = BorderValues.Single, Color = "CBD5E1", Size = 4 },
            new InsideHorizontalBorder { Val = BorderValues.Single, Color = "E2E8F0", Size = 4 },
            new InsideVerticalBorder { Val = BorderValues.Single, Color = "E2E8F0", Size = 4 });

        var props = new TableProperties(
            new TableWidth { Width = "5000", Type = TableWidthUnitValues.Pct },
            borders);
        return new Table(props);
    }

    private static TableRow CreateRow(IEnumerable<string> cells, bool isHeader, string? shadeHex)
    {
        var row = new TableRow();
        if (isHeader) row.Append(new TableRowProperties(new TableHeader()));
        foreach (var text in cells)
        {
            var cellProps = new TableCellProperties(
                new TableCellMargin(
                    new TopMargin { Width = "60", Type = TableWidthUnitValues.Dxa },
                    new BottomMargin { Width = "60", Type = TableWidthUnitValues.Dxa },
                    new LeftMargin { Width = "100", Type = TableWidthUnitValues.Dxa },
                    new RightMargin { Width = "100", Type = TableWidthUnitValues.Dxa }));
            if (!string.IsNullOrEmpty(shadeHex))
                cellProps.Append(new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = shadeHex });

            var p = CreateParagraph(text, bold: isHeader, fontSizeHalfPts: "17", colorHex: isHeader ? "FFFFFF" : "0F172A", spaceAfter: "0");
            row.Append(new TableCell(cellProps, p));
        }
        return row;
    }

    private static Paragraph CreateParagraph(string text, bool bold, string fontSizeHalfPts, string colorHex, string spaceAfter)
    {
        var runProps = new RunProperties(
            new RunFonts { Ascii = "Calibri", HighAnsi = "Calibri" },
            new FontSize { Val = fontSizeHalfPts },
            new Color { Val = colorHex });
        if (bold) runProps.Append(new Bold());

        var run = new Run(runProps, new Text(text) { Space = SpaceProcessingModeValues.Preserve });
        var pProps = new ParagraphProperties(new SpacingBetweenLines { After = spaceAfter, Before = "0" });
        return new Paragraph(pProps, run);
    }
}
