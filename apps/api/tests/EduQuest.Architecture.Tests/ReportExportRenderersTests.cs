using System.Text;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Infrastructure.Reporting.Renderers;
using Xunit;

namespace EduQuest.Architecture.Tests;

public sealed class ReportExportRenderersTests
{
    private static ReportDocument BuildSampleDocument() =>
        new(
            ReportKey: "monthly-system-purchases",
            Title: "Monthly System Purchases Report (2026-12)",
            Subtitle: "Currency-safe system purchase totals",
            PeriodLabel: "2026-12",
            GeneratedByActorId: "admin@eduquest.internal",
            GeneratedAtUtc: new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero),
            Kpis:
            [
                new("Posted Purchases", "2", "2 systems"),
                new("Net Spend by Currency", "PHP 5,000.00 | USD 40.00")
            ],
            Sections:
            [
                new(
                    "Spend by System",
                    "Monthly System Purchases Summary (2026-12)",
                    [
                        new("System Name"),
                        new("Notes"),
                        new("Purchases", ReportColumnKind.Integer),
                        new("Total Paid", ReportColumnKind.Decimal),
                        new("Paid Date", ReportColumnKind.Date)
                    ],
                    [
                        ["ChatGPT Team", "=HYPERLINK(\"http://evil\")", 1, 5000.00m, new DateOnly(2026, 12, 5)],
                        ["Figma Org", "Normal note", 1, 40.00m, new DateOnly(2026, 12, 4)]
                    ])
            ],
            PrimaryRowCount: 2);

    [Fact]
    public void CsvRenderer_ShouldIncludeUtf8Bom_AndGuardFormulaInjection()
    {
        var bytes = new CsvReportRenderer().Render(BuildSampleDocument());
        Assert.True(bytes.Length > 3);
        Assert.Equal(0xEF, bytes[0]);
        Assert.Equal(0xBB, bytes[1]);
        Assert.Equal(0xBF, bytes[2]);

        var text = Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
        Assert.Contains("'=HYPERLINK(", text);
        Assert.Contains("ChatGPT Team", text);
    }

    [Fact]
    public void XlsxRenderer_ShouldProduceValidZipArchive()
    {
        var bytes = new XlsxReportRenderer().Render(BuildSampleDocument());
        Assert.True(bytes.Length > 100);
        Assert.Equal((byte)'P', bytes[0]);
        Assert.Equal((byte)'K', bytes[1]);
    }

    [Fact]
    public void DocxRenderer_ShouldProduceValidWordOpenXmlArchive()
    {
        var bytes = new DocxReportRenderer().Render(BuildSampleDocument());
        Assert.True(bytes.Length > 100);
        Assert.Equal((byte)'P', bytes[0]);
        Assert.Equal((byte)'K', bytes[1]);
    }

    [Fact]
    public void PdfRenderer_ShouldProduceValidPdfHeader()
    {
        var bytes = new PdfReportRenderer().Render(BuildSampleDocument());
        Assert.True(bytes.Length > 200);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));
    }
}
