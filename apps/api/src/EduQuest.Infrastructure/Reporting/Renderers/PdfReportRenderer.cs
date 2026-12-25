using System.Globalization;
using EduQuest.Application.Abstractions.Reporting;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace EduQuest.Infrastructure.Reporting.Renderers;

public sealed class PdfReportRenderer : IReportFormatRenderer
{
    static PdfReportRenderer()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public ReportExportFormat Format => ReportExportFormat.Pdf;
    public string FileExtension => "pdf";
    public string ContentType => "application/pdf";

    public byte[] Render(ReportDocument document)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontSize(8.5f).FontColor("#0F172A"));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(left =>
                        {
                            left.Item().Text(document.Title).Bold().FontSize(14).FontColor("#1E3A8A");
                            left.Item().Text(document.Subtitle).FontSize(9).FontColor("#475569");
                        });
                        row.ConstantItem(220).AlignRight().Column(right =>
                        {
                            right.Item().Text($"Period: {document.PeriodLabel}").SemiBold().FontSize(8.5f);
                            right.Item().Text($"Generated: {document.GeneratedAtUtc.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture)}").FontSize(8).FontColor("#64748B");
                            right.Item().Text($"Actor: {document.GeneratedByActorId}").FontSize(8).FontColor("#64748B");
                        });
                    });
                    col.Item().PaddingTop(6).LineHorizontal(1).LineColor("#CBD5E1");
                });

                page.Content().PaddingTop(10).Column(col =>
                {
                    col.Spacing(12);

                    if (document.Kpis.Count > 0)
                    {
                        col.Item().Row(row =>
                        {
                            row.Spacing(8);
                            foreach (var kpi in document.Kpis)
                            {
                                row.RelativeItem().Border(1).BorderColor("#CBD5E1").Background("#F8FAFC").Padding(8).Column(k =>
                                {
                                    k.Item().Text(kpi.Label).FontSize(7.5f).FontColor("#64748B").SemiBold();
                                    k.Item().PaddingTop(2).Text(kpi.Value).FontSize(11).Bold().FontColor("#0F172A");
                                    if (!string.IsNullOrWhiteSpace(kpi.Detail))
                                        k.Item().PaddingTop(2).Text(kpi.Detail).FontSize(7.5f).FontColor("#475569");
                                });
                            }
                        });
                    }

                    foreach (var section in document.Sections)
                    {
                        col.Item().Column(secCol =>
                        {
                            secCol.Spacing(4);
                            secCol.Item().Text(section.Title).Bold().FontSize(10.5f).FontColor("#1E293B");

                            if (section.Rows.Count == 0)
                            {
                                secCol.Item().Text("No matching records for the selected filters.").Italic().FontColor("#64748B");
                                return;
                            }

                            secCol.Item().Table(table =>
                            {
                                table.ColumnsDefinition(cols =>
                                {
                                    foreach (var c in section.Columns)
                                    {
                                        cols.RelativeColumn(c.Kind is ReportColumnKind.Integer or ReportColumnKind.Decimal or ReportColumnKind.Date ? 1f : 1.5f);
                                    }
                                });

                                table.Header(header =>
                                {
                                    foreach (var c in section.Columns)
                                    {
                                        header.Cell().Background("#1E3A8A").Padding(4)
                                            .Text(c.Header).Bold().FontSize(8).FontColor(Colors.White);
                                    }
                                });

                                for (var r = 0; r < section.Rows.Count; r++)
                                {
                                    var rowData = section.Rows[r];
                                    var bg = r % 2 == 0 ? "#FFFFFF" : "#F8FAFC";
                                    for (var c = 0; c < section.Columns.Count; c++)
                                    {
                                        var text = c < rowData.Count
                                            ? CsvReportRenderer.FormatValue(rowData[c], section.Columns[c].Kind)
                                            : string.Empty;
                                        var cell = table.Cell().Background(bg).BorderBottom(0.5f).BorderColor("#E2E8F0").Padding(4);
                                        if (section.Columns[c].Kind is ReportColumnKind.Integer or ReportColumnKind.Decimal)
                                            cell.AlignRight().Text(text).FontSize(8);
                                        else
                                            cell.Text(text).FontSize(8);
                                    }
                                }
                            });
                        });
                    }
                });

                page.Footer().AlignRight().Text(text =>
                {
                    text.Span("EduQuest Admin Infrastructure · Page ").FontSize(8).FontColor("#64748B");
                    text.CurrentPageNumber().FontSize(8).SemiBold();
                    text.Span(" of ").FontSize(8).FontColor("#64748B");
                    text.TotalPages().FontSize(8).SemiBold();
                });
            });
        }).GeneratePdf();
    }
}
