using System.Globalization;
using EduQuest.Application.Abstractions.Billing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace EduQuest.Infrastructure.Billing;

/// <summary>One-page A4 summary of an upcoming renewal. It says clearly that it is not a supplier document.</summary>
public sealed class RenewalSummaryPdfRenderer : IRenewalSummaryRenderer
{
    public const string Disclaimer =
        "Prepared by EduQuest from its own subscription records. This is not an official receipt, " +
        "an invoice or a quotation from the supplier. It is not proof of payment. " +
        "The final charge may differ from the amount shown.";

    private const string Ink = "#39164B";
    private const string Muted = "#57505E";
    private const string Line = "#DDD8E2";

    static RenewalSummaryPdfRenderer()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Render(RenewalSummaryDocument document) =>
        Document.Create(container => container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(40);
            page.DefaultTextStyle(x => x.FontSize(10.5f).FontColor(Ink));

            page.Header().Column(col =>
            {
                col.Item().Row(row =>
                {
                    row.RelativeItem().Text("Subscription renewal summary").Bold().FontSize(20);
                    row.ConstantItem(110).AlignRight().Text("EDUQUEST").Bold().FontSize(12).FontColor("#7A159D");
                });
                col.Item().PaddingTop(4).Text($"Reference {document.Reference}  ·  Prepared {Date(document.PreparedOn)}")
                    .FontColor(Muted);
                col.Item().PaddingTop(8).LineHorizontal(2).LineColor("#C29D24");
            });

            page.Content().PaddingTop(18).Column(col =>
            {
                col.Spacing(18);
                col.Item().Element(c => Details(c, "Renewal",
                [
                    ("Service", document.ServiceName),
                    ("Plan", document.PlanName),
                    ("Billing cycle", document.BillingCycle),
                    ("Due date", Date(document.DueDate)),
                    ("Expected coverage", document is { PeriodStart: { } start, PeriodEnd: { } end }
                        ? $"{Date(start)} to {Date(end)}"
                        : "One-time charge"),
                    ("Category", document.CategoryName)
                ]));
                col.Item().Element(c => Details(c, "Supplier",
                [
                    ("Name", document.SupplierName),
                    ("Address", document.SupplierAddress),
                    ("VAT or non-VAT", document.VatLabel)
                ]));
                col.Item().Element(c => Charges(c, document));
            });

            page.Footer().BorderTop(1).BorderColor(Line).PaddingTop(8).Text(Disclaimer).FontSize(8.5f).FontColor(Muted);
        })).WithMetadata(new DocumentMetadata
        {
            Title = $"Subscription renewal summary {document.Reference}"
        }).GeneratePdf();

    private static void Details(IContainer container, string title, IReadOnlyList<(string Label, string? Value)> rows) =>
        container.Column(col =>
        {
            col.Item().PaddingBottom(4).Text(title).Bold().FontSize(12);
            foreach (var (label, value) in rows)
            {
                col.Item().BorderBottom(1).BorderColor(Line).PaddingVertical(5).Row(row =>
                {
                    row.ConstantItem(140).Text(label).FontColor(Muted);
                    row.RelativeItem().Text(string.IsNullOrWhiteSpace(value) ? "Not set" : value);
                });
            }
        });

    private static void Charges(IContainer container, RenewalSummaryDocument document) =>
        container.Column(col =>
        {
            var amount = $"{document.CurrencyCode} {document.Amount.ToString("N2", CultureInfo.InvariantCulture)}";
            col.Item().PaddingBottom(4).Text("Expected charge").Bold().FontSize(12);
            col.Item().Background("#F6F5F8").Padding(8).Row(row =>
            {
                row.RelativeItem().Text("Item").SemiBold();
                row.ConstantItem(70).AlignRight().Text("Quantity").SemiBold();
                row.ConstantItem(130).AlignRight().Text("Amount").SemiBold();
            });
            col.Item().Padding(8).Row(row =>
            {
                row.RelativeItem().Text($"{document.ServiceName}, {document.PlanName}");
                row.ConstantItem(70).AlignRight().Text("1");
                row.ConstantItem(130).AlignRight().Text(amount);
            });
            col.Item().BorderTop(1).BorderColor(Ink).Padding(8).Row(row =>
            {
                row.RelativeItem().Text("Expected total").Bold();
                row.ConstantItem(200).AlignRight().Text(amount).Bold().FontSize(13);
            });
        });

    private static string Date(DateOnly value) => value.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
}
