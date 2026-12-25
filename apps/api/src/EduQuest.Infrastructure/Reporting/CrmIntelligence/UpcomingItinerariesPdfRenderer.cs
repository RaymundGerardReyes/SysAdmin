using EduQuest.Application.Abstractions.Reporting;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace EduQuest.Infrastructure.Reporting.CrmIntelligence;

/// <summary>
/// Readability-first A3 Landscape PDF renderer for Upcoming Itineraries (10pt body typography,
/// never squeezed below 90%, semantic Task Owner &amp; Source Review sections, no Task Id exposed).
/// </summary>
internal static class UpcomingItinerariesPdfRenderer
{
    static UpcomingItinerariesPdfRenderer()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public static byte[] Render(UpcomingItinerariesReportDto report)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A3.Landscape());
                page.Margin(18, Unit.Point);
                page.DefaultTextStyle(x => x.FontSize(10f).FontColor("#39164B"));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(left =>
                        {
                            left.Item().Text("Upcoming itineraries").Bold().FontSize(20).FontColor("#39164B");
                            left.Item().Text($"{report.WindowLabel}  ·  Source: {report.SourceLabel}  ·  Open / active tasks only")
                                .FontSize(9.5f).FontColor("#57505E");
                        });
                        row.ConstantItem(180).AlignRight().Column(right =>
                        {
                            right.Item().Text("EDUQUEST").Bold().FontSize(11).FontColor("#7A159D");
                            right.Item().Text("Planning view · Readable A3").FontSize(9).FontColor("#57505E");
                        });
                    });
                    col.Item().PaddingTop(4).LineHorizontal(2).LineColor("#C29D24");
                });

                page.Content().PaddingTop(10).Column(col =>
                {
                    col.Spacing(12);

                    // Top 4 KPI Cards
                    col.Item().Row(row =>
                    {
                        row.Spacing(10);
                        RenderKpiCard(row.RelativeItem(), "Upcoming plans", report.UpcomingPlansCount.ToString("N0"), "Eligible rows in window", "#7A159D", "#FFFFFF", "#39164B");
                        RenderKpiCard(row.RelativeItem(), "Task owners", report.TaskOwnerCount.ToString("N0"), "Separate owner sections", "#7A159D", "#FFFFFF", "#39164B");
                        RenderKpiCard(row.RelativeItem(), "Planned dates", report.PlannedDateCount.ToString("N0"), "Distinct Due Dates", "#7A159D", "#FFFFFF", "#39164B");
                        var hasReviews = report.ReviewItemCount > 0;
                        RenderKpiCard(row.RelativeItem(), "Review items", report.ReviewItemCount.ToString("N0"),
                            hasReviews ? "See source review below" : "No blocking source flags",
                            hasReviews ? "#C29D24" : "#15644B",
                            hasReviews ? "#FFF9E8" : "#EFF9F5",
                            hasReviews ? "#694A00" : "#15644B");
                    });

                    if (report.OwnerSections.Count == 0)
                    {
                        col.Item().Border(1).BorderColor("#DDD8E2").Background("#F6F5F8").Padding(16)
                            .AlignCenter().Text($"No open/active itinerary tasks were found between {report.WindowLabel}.")
                            .Bold().FontSize(11).FontColor("#57505E");
                    }
                    else
                    {
                        foreach (var sec in report.OwnerSections)
                        {
                            col.Item().Column(secCol =>
                            {
                                // Owner Band
                                secCol.Item().Background("#7A159D").BorderBottom(2).BorderColor("#C29D24")
                                    .PaddingHorizontal(10).PaddingVertical(6).Row(r =>
                                    {
                                        r.RelativeItem().Text(sec.TaskOwner).Bold().FontSize(12).FontColor(Colors.White);
                                        r.ConstantItem(300).AlignRight().Text(
                                            $"{sec.PlanCount} {(sec.PlanCount == 1 ? "plan" : "plans")}   ·   {sec.DistinctDateCount} {(sec.DistinctDateCount == 1 ? "date" : "dates")}   ·   {sec.DateSpanLabel}")
                                            .Bold().FontSize(9.5f).FontColor(Colors.White);
                                    });

                                secCol.Item().Table(table =>
                                {
                                    table.ColumnsDefinition(cols =>
                                    {
                                        cols.ConstantColumn(85);  // Due date
                                        cols.ConstantColumn(115); // Type
                                        cols.RelativeColumn(2.2f);// Subject
                                        cols.RelativeColumn(1.6f);// Related to
                                        cols.RelativeColumn(1.3f);// Contact
                                        cols.ConstantColumn(75);  // Priority
                                        cols.ConstantColumn(95);  // Status
                                        cols.RelativeColumn(2.3f);// Notes
                                    });

                                    table.Header(h =>
                                    {
                                        foreach (var title in new[] { "Due date", "Type", "Subject", "Related to", "Contact", "Priority", "Status", "Notes" })
                                        {
                                            h.Cell().Background("#F5EDF9").BorderBottom(1).BorderColor("#DDD8E2")
                                                .Padding(5).Text(title).Bold().FontSize(9).FontColor("#39164B");
                                        }
                                    });

                                    foreach (var item in sec.Items)
                                    {
                                        table.Cell().BorderBottom(0.5f).BorderColor("#DDD8E2").Padding(5).Text(item.DueDateLabel).Bold().FontSize(9.5f);
                                        table.Cell().Background("#F5EDF9").BorderBottom(0.5f).BorderColor("#DDD8E2").Padding(5).Text(item.ItineraryType).Bold().FontSize(9).FontColor("#7A159D");
                                        table.Cell().BorderBottom(0.5f).BorderColor("#DDD8E2").Padding(5).Text(item.Subject).Bold().FontSize(9.5f);
                                        table.Cell().BorderBottom(0.5f).BorderColor("#DDD8E2").Padding(5).Text(item.RelatedTo).FontSize(9.5f);
                                        table.Cell().BorderBottom(0.5f).BorderColor("#DDD8E2").Padding(5).Text(item.ContactName).FontSize(9.5f);
                                        table.Cell().BorderBottom(0.5f).BorderColor("#DDD8E2").Padding(5).Text(item.Priority).Bold().FontSize(9);
                                        table.Cell().BorderBottom(0.5f).BorderColor("#DDD8E2").Padding(5).Text(item.Status).Bold().FontSize(9).FontColor("#15644B");
                                        table.Cell().BorderBottom(0.5f).BorderColor("#DDD8E2").Padding(5).Text(item.Notes).FontSize(9.5f);
                                    }
                                });
                            });
                        }
                    }

                    // Source Review section
                    RenderSourceReview(col, report);
                });

                page.Footer().Row(row =>
                {
                    row.RelativeItem().Text("EduQuest | Upcoming Itineraries (Task Id omitted)").FontSize(8.5f).FontColor("#57505E");
                    row.RelativeItem().AlignCenter().Text($"Planning window: {report.WindowLabel}").FontSize(8.5f).FontColor("#57505E");
                    row.RelativeItem().AlignRight().Text(t =>
                    {
                        t.Span("Page ").FontSize(8.5f).FontColor("#57505E");
                        t.CurrentPageNumber().FontSize(8.5f).Bold();
                        t.Span(" of ").FontSize(8.5f).FontColor("#57505E");
                        t.TotalPages().FontSize(8.5f).Bold();
                    });
                });
            });
        }).GeneratePdf();
    }

    private static void RenderKpiCard(IContainer container, string label, string value, string note, string accent, string fill, string ink)
    {
        container.Border(1).BorderColor("#DDD8E2").BorderTop(2.5f).BorderColor(accent).Background(fill).Padding(8).Column(c =>
        {
            c.Item().Row(r =>
            {
                r.RelativeItem().Text(label).Bold().FontSize(9).FontColor("#57505E");
                r.ConstantItem(80).AlignRight().Text(value).Bold().FontSize(16).FontColor(ink);
            });
            c.Item().PaddingTop(2).Text(note).FontSize(8.5f).FontColor("#57505E");
        });
    }

    private static void RenderSourceReview(ColumnDescriptor col, UpcomingItinerariesReportDto report)
    {
        var s = report.SourceSummary;
        col.Item().PaddingTop(6).Column(rev =>
        {
            rev.Item().Background("#FFF9E8").BorderTop(2).BorderColor("#C29D24").Padding(6).Row(r =>
            {
                r.RelativeItem().Text("Source review").Bold().FontSize(11).FontColor("#694A00");
                r.ConstantItem(200).AlignRight().Text("Not a performance score").Bold().FontSize(9).FontColor("#694A00");
            });

            rev.Item().Border(1).BorderColor("#DDD8E2").Padding(6).Text(
                $"Source rows: {s.TotalSourceRows:N0}   ·   Included: {s.IncludedRows:N0}   ·   Outside window: {s.OutsideWindowRows:N0}   ·   Closed: {s.ClosedRows:N0}   ·   " +
                $"Unknown status: {s.UnknownStatusRows:N0}   ·   Invalid date: {s.InvalidDateRows:N0}   ·   Blank owner: {s.BlankOwnerRows:N0}   ·   Excluded owner: {s.ExcludedOwnerRows:N0}   ·   Duplicates: {s.DuplicateIdRows:N0}")
                .FontSize(9).FontColor("#57505E");
        });
    }
}
