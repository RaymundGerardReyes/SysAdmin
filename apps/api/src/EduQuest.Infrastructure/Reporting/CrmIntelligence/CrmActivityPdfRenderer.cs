using EduQuest.Application.Abstractions.Reporting;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace EduQuest.Infrastructure.Reporting.CrmIntelligence;

/// <summary>
/// Controlled A3 Landscape PDF renderer for Activity Intelligence &amp; Call/Talk KPI.
/// Supports both company-wide export and single Done By person KPI evidence export.
/// </summary>
internal static class CrmActivityPdfRenderer
{
    static CrmActivityPdfRenderer()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public static byte[] Render(CrmActivityReportDto report, string? selectedPerson = null)
    {
        var filteredActors = string.IsNullOrWhiteSpace(selectedPerson)
            ? report.Actors
            : report.Actors.Where(a => string.Equals(a.PersonName, selectedPerson.Trim(), StringComparison.OrdinalIgnoreCase)).ToArray();

        var isSinglePerson = !string.IsNullOrWhiteSpace(selectedPerson) && filteredActors.Count == 1;
        var title = isSinglePerson
            ? $"{filteredActors[0].PersonName}  |  KPI evidence dashboard"
            : "Activity Logs  |  Company overview & KPI evidence";

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A3.Landscape());
                page.Margin(18, Unit.Point);
                page.DefaultTextStyle(x => x.FontSize(9.5f).FontColor("#39164B"));

                page.Header().Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Column(left =>
                        {
                            left.Item().Text(title).Bold().FontSize(19).FontColor("#39164B");
                            left.Item().Text(
                                $"Activity: {report.ActivityStart:dd MMM yyyy} - {report.ActivityEnd:dd MMM yyyy} ({report.ActivityDays}d)  ·  Plans: {report.PlanningStart:dd MMM yyyy} - {report.PlanningEnd:dd MMM yyyy}  ·  {report.TargetStageLabel}")
                                .FontSize(9).FontColor("#57505E");
                        });
                        row.ConstantItem(180).AlignRight().Column(right =>
                        {
                            right.Item().Text("EDUQUEST").Bold().FontSize(11).FontColor("#7A159D");
                            right.Item().Text("Activity Intelligence · A3").FontSize(9).FontColor("#57505E");
                        });
                    });
                    col.Item().PaddingTop(4).LineHorizontal(2).LineColor("#C29D24");
                });

                page.Content().PaddingTop(10).Column(col =>
                {
                    col.Spacing(12);

                    if (!isSinglePerson)
                    {
                        col.Item().Row(r =>
                        {
                            r.Spacing(10);
                            RenderCard(r.RelativeItem(), "PEOPLE ANALYZED", report.PeopleAnalyzedCount.ToString("N0"), "After configured exclusions", "#39164B");
                            RenderCard(r.RelativeItem(), "LOGGED ACTIONS", report.PeriodLoggedActionsCount.ToString("N0"), "All dated actions in period", "#7A159D");
                            RenderCard(r.RelativeItem(), "ACTIVITY CHANGES", report.PeriodActivityChangesCount.ToString("N0"), "Task / Call / Meeting / Note edits", "#7A159D");
                            RenderCard(r.RelativeItem(), "DISTINCT CALL / TALK KPI", report.TotalDistinctTalkKpiCount.ToString("N0"), "15-min burst deduplicated", "#694A00");
                        });

                        RenderActorsOverviewTable(col, filteredActors);
                    }

                    foreach (var actor in filteredActors)
                    {
                        RenderPersonSection(col, report, actor);
                    }
                });

                page.Footer().Row(r =>
                {
                    r.RelativeItem().Text($"EduQuest | Activity Intelligence · Source: {report.AuditSourceLabel}").FontSize(8.5f).FontColor("#57505E");
                    r.RelativeItem().AlignRight().Text(t =>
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

    private static void RenderActorsOverviewTable(ColumnDescriptor col, IReadOnlyList<CrmActorSummaryDto> actors)
    {
        col.Item().Table(table =>
        {
            table.ColumnsDefinition(cols =>
            {
                cols.RelativeColumn(2.1f); // Person
                cols.ConstantColumn(75);   // Period
                cols.ConstantColumn(80);   // Changes
                cols.ConstantColumn(90);   // Talk KPI
                cols.ConstantColumn(65);   // Meetings
                cols.ConstantColumn(65);   // Calls
                cols.ConstantColumn(65);   // Tasks
                cols.ConstantColumn(115);  // Latest Edit
                cols.RelativeColumn(1.6f); // Activity Review
                cols.RelativeColumn(1.6f); // Planning Review
            });

            table.Header(h =>
            {
                foreach (var title in new[] { "Person", "Logged", "Changes", "Talk KPI", "Meetings", "Calls", "Tasks", "Latest Edit", "Activity Review", "Upcoming Plans" })
                {
                    h.Cell().Background("#7A159D").Padding(5).Text(title).Bold().FontSize(8.5f).FontColor(Colors.White);
                }
            });

            foreach (var a in actors)
            {
                table.Cell().BorderBottom(0.5f).BorderColor("#DDD8E2").Padding(5).Text(a.PersonName).Bold();
                table.Cell().BorderBottom(0.5f).BorderColor("#DDD8E2").Padding(5).AlignRight().Text(a.PeriodEvents.ToString("N0"));
                table.Cell().BorderBottom(0.5f).BorderColor("#DDD8E2").Padding(5).AlignRight().Text(a.ActivityChanges.ToString("N0"));
                table.Cell().Background("#FFF9E8").BorderBottom(0.5f).BorderColor("#DDD8E2").Padding(5).AlignRight().Text(a.DistinctTalkKpi.ToString("N0")).Bold().FontColor("#694A00");
                table.Cell().BorderBottom(0.5f).BorderColor("#DDD8E2").Padding(5).AlignRight().Text(a.MeetingEvents.ToString("N0"));
                table.Cell().BorderBottom(0.5f).BorderColor("#DDD8E2").Padding(5).AlignRight().Text(a.CallEvents.ToString("N0"));
                table.Cell().BorderBottom(0.5f).BorderColor("#DDD8E2").Padding(5).AlignRight().Text(a.TaskEvents.ToString("N0"));
                table.Cell().BorderBottom(0.5f).BorderColor("#DDD8E2").Padding(5).Text(a.LatestEditLabel ?? "-").FontSize(8.5f);
                table.Cell().BorderBottom(0.5f).BorderColor("#DDD8E2").Padding(5).Text(a.ActivityReviewStatus).FontSize(8.5f);
                table.Cell().BorderBottom(0.5f).BorderColor("#DDD8E2").Padding(5).Text(a.PlanningReviewStatus).FontSize(8.5f);
            }
        });
    }

    private static void RenderPersonSection(ColumnDescriptor col, CrmActivityReportDto report, CrmActorSummaryDto actor)
    {
        var events = report.PeriodEvents
            .Where(e => string.Equals(e.DoneBy, actor.PersonName, StringComparison.OrdinalIgnoreCase))
            .Take(60)
            .ToArray();

        col.Item().PaddingTop(6).Column(sec =>
        {
            sec.Item().Background("#F5EDF9").BorderLeft(3).BorderColor("#7A159D").Padding(7).Row(r =>
            {
                r.RelativeItem().Text($"{actor.PersonName}  ·  Distinct Call/Talk KPI: {actor.DistinctTalkKpi}  ·  Activity Changes: {actor.ActivityChanges}  ·  Active Dates: {actor.ActiveDatesCount}")
                    .Bold().FontSize(11).FontColor("#39164B");
                r.ConstantItem(260).AlignRight().Text($"{actor.ActivityReviewStatus}  |  {actor.PlanningReviewStatus}")
                    .FontSize(9).FontColor("#57505E");
            });

            if (events.Length == 0)
            {
                sec.Item().Padding(6).Text("No dated audit events for this user in the selected reporting window.").Italic().FontColor("#57505E");
                return;
            }

            sec.Item().Table(table =>
            {
                table.ColumnsDefinition(cols =>
                {
                    cols.ConstantColumn(110); // Audited Time
                    cols.ConstantColumn(85);  // Action
                    cols.ConstantColumn(80);  // Module
                    cols.RelativeColumn(2.0f);// Record Name
                    cols.RelativeColumn(1.5f);// Related Name
                    cols.RelativeColumn(1.4f);// Account Name
                    cols.RelativeColumn(2.2f);// Talk KPI Status
                });

                table.Header(h =>
                {
                    foreach (var title in new[] { "Audited Time", "Action", "Module", "Record Name", "Related Name", "Account Name", "Call/Talk KPI Status" })
                    {
                        h.Cell().Background("#F6F5F8").BorderBottom(1).BorderColor("#DDD8E2").Padding(4).Text(title).Bold().FontSize(8.5f);
                    }
                });

                foreach (var e in events)
                {
                    table.Cell().BorderBottom(0.5f).BorderColor("#DDD8E2").Padding(4).Text(e.AuditedTimeLabel).FontSize(8.5f);
                    table.Cell().BorderBottom(0.5f).BorderColor("#DDD8E2").Padding(4).Text(e.Action).FontSize(8.5f);
                    table.Cell().BorderBottom(0.5f).BorderColor("#DDD8E2").Padding(4).Text(e.Module).FontSize(8.5f);
                    table.Cell().BorderBottom(0.5f).BorderColor("#DDD8E2").Padding(4).Text(e.RecordName).Bold().FontSize(8.5f);
                    table.Cell().BorderBottom(0.5f).BorderColor("#DDD8E2").Padding(4).Text(e.RelatedName).FontSize(8.5f);
                    table.Cell().BorderBottom(0.5f).BorderColor("#DDD8E2").Padding(4).Text(e.AccountName).FontSize(8.5f);
                    var counted = e.TalkKpiStatus.StartsWith("COUNTED", StringComparison.Ordinal);
                    table.Cell().Background(counted ? "#EFF9F5" : "#FFFFFF").BorderBottom(0.5f).BorderColor("#DDD8E2").Padding(4)
                        .Text(e.TalkKpiStatus).FontSize(8f).FontColor(counted ? "#15644B" : "#57505E");
                }
            });
        });
    }

    private static void RenderCard(IContainer container, string label, string value, string note, string ink)
    {
        container.Border(1).BorderColor("#DDD8E2").BorderTop(2.5f).BorderColor("#7A159D").Background(Colors.White).Padding(8).Column(c =>
        {
            c.Item().Row(r =>
            {
                r.RelativeItem().Text(label).Bold().FontSize(8.5f).FontColor("#57505E");
                r.ConstantItem(70).AlignRight().Text(value).Bold().FontSize(15).FontColor(ink);
            });
            c.Item().PaddingTop(2).Text(note).FontSize(8f).FontColor("#57505E");
        });
    }
}
