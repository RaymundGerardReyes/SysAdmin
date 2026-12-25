using System.Globalization;
using ClosedXML.Excel;
using EduQuest.Application.Abstractions.Reporting;

namespace EduQuest.Infrastructure.Reporting.CrmIntelligence;

/// <summary>
/// Renders the multi-sheet EduQuest Activity Intelligence workbook:
/// Activity Logs, Event Details, People Metrics, Itineraries, Data Checks, Guide, and per-person sheets.
/// </summary>
internal static class CrmActivityXlsxRenderer
{
    private static readonly XLColor Purple = XLColor.FromHtml("#7A159D");
    private static readonly XLColor Gold = XLColor.FromHtml("#C29D24");
    private static readonly XLColor Navy = XLColor.FromHtml("#39164B");
    private static readonly XLColor GoldInk = XLColor.FromHtml("#694A00");
    private static readonly XLColor GoldWash = XLColor.FromHtml("#FFF9E8");
    private static readonly XLColor Lavender = XLColor.FromHtml("#F5EDF9");
    private static readonly XLColor LightGray = XLColor.FromHtml("#F6F5F8");
    private static readonly XLColor Border = XLColor.FromHtml("#DDD8E2");

    public static byte[] Render(CrmActivityReportDto report)
    {
        using var wb = new XLWorkbook();
        var windowText = $"{report.ActivityStart:dd MMM yyyy} - {report.ActivityEnd:dd MMM yyyy} ({report.ActivityDays}d)  |  Plans: {report.PlanningStart:dd MMM yyyy} - {report.PlanningEnd:dd MMM yyyy}";

        BuildDashboardSheet(wb, report, windowText);
        BuildEventDetailsSheet(wb, report, windowText);
        BuildPeopleMetricsSheet(wb, report, windowText);
        BuildItinerariesSheet(wb, report, windowText);
        BuildDataChecksSheet(wb, report, windowText);
        BuildGuideSheet(wb, report, windowText);

        foreach (var actor in report.Actors)
        {
            BuildPersonSheet(wb, report, actor, windowText);
        }

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static void BuildDashboardSheet(XLWorkbook wb, CrmActivityReportDto r, string windowText)
    {
        var ws = CreateBrandedSheet(wb, "Activity Logs", Purple, "Activity Logs | Company overview", windowText, 12);

        WriteKpi(ws, 1, 4, "PEOPLE ANALYZED", r.PeopleAnalyzedCount, "After configured exclusion");
        WriteKpi(ws, 4, 4, "LOGGED ACTIONS", r.PeriodLoggedActionsCount, "All actions recorded in period");
        WriteKpi(ws, 7, 4, "ACTIVITY CHANGES", r.PeriodActivityChangesCount, "Task / Call / Meeting / Note edits");
        WriteKpi(ws, 10, 4, "CALL / TALK KPI", r.TotalDistinctTalkKpiCount, r.TargetStageLabel);

        ws.Range(7, 1, 7, 12).Merge().Value =
            "KPI SOURCE RULE | Added Call/Calls or Event/Events rows + Added/Updated rows with standalone Visit in Record Name (1 credit per identity per rolling 15-min burst).";
        ws.Range(7, 1, 7, 12).Style.Fill.SetBackgroundColor(GoldWash).Font.SetFontSize(9).Font.SetFontColor(GoldInk);

        string[] headers =
        [
            "Person", "Logged Actions", "Activity Changes", "Distinct Call/Talk KPI",
            "Meetings", "Tasks", "Notes", "Latest Edit",
            "Activity Review", "KPI Source Status", "Upcoming Plans", "Added / Updated"
        ];
        WriteTable(ws, 9, headers, r.Actors.Select(a => new object?[]
        {
            a.PersonName, a.PeriodEvents, a.ActivityChanges, a.DistinctTalkKpi,
            a.MeetingEvents, a.TaskEvents, a.NoteEvents, a.LatestEditLabel ?? "",
            a.ActivityReviewStatus, a.TalkKpiStatus, a.PlanningReviewStatus, $"{a.AddedCount} / {a.UpdatedCount}"
        }).ToList());
    }

    private static void BuildEventDetailsSheet(XLWorkbook wb, CrmActivityReportDto r, string windowText)
    {
        var ws = CreateBrandedSheet(wb, "Event Details", Purple, "Logged actions | Detailed records", windowText, 14);
        string[] headers =
        [
            "Source Row", "Done By", "Audited Time", "Action", "Action Group",
            "Module", "Activity Group", "Record Name", "Related Module",
            "Related Name", "Account Name", "Core Activity", "Repeat Extra", "Call/Talk KPI Status"
        ];
        WriteTable(ws, 4, headers, r.PeriodEvents.Select(e => new object?[]
        {
            e.SourceRow, e.DoneBy, e.AuditedTimeLabel, e.Action, e.ActionGroup,
            e.Module, e.ActivityGroup, e.RecordName, e.RelatedModule,
            e.RelatedName, e.AccountName, e.IsCoreActivity ? "Yes" : "No",
            e.IsRepeatExtra ? "Yes" : "No", e.TalkKpiStatus
        }).ToList());
    }

    private static void BuildPeopleMetricsSheet(XLWorkbook wb, CrmActivityReportDto r, string windowText)
    {
        var ws = CreateBrandedSheet(wb, "People Metrics", Gold, "Detailed activity metrics", windowText, 16);
        string[] headers =
        [
            "Person", "All Source", "In-Period", "Activity Changes", "Distinct Talk KPI",
            "Tasks", "Calls", "Meetings", "Notes", "Emails", "Pipelines",
            "Added", "Updated", "Deleted", "Repeats", "Active Dates"
        ];
        WriteTable(ws, 4, headers, r.Actors.Select(a => new object?[]
        {
            a.PersonName, a.AllSourceEvents, a.PeriodEvents, a.ActivityChanges, a.DistinctTalkKpi,
            a.TaskEvents, a.CallEvents, a.MeetingEvents, a.NoteEvents, a.EmailEvents, a.PipelineEvents,
            a.AddedCount, a.UpdatedCount, a.DeletedCount, a.RepeatExtras, a.ActiveDatesCount
        }).ToList());
    }

    private static void BuildItinerariesSheet(XLWorkbook wb, CrmActivityReportDto r, string windowText)
    {
        var ws = CreateBrandedSheet(wb, "Itineraries", Gold, "Itineraries | Planning coverage", windowText, 11);
        string[] headers =
        [
            "Person", "Scheduled Rows", "Meetings", "Visits", "Calls", "Tasks",
            "Other", "Scheduled Dates", "Later-Window Rows", "Latest Plan", "Planning Review"
        ];
        WriteTable(ws, 4, headers, r.Actors.Select(a => r.PlanProvided
            ? new object?[]
            {
                a.PersonName, a.PlannedCount, a.PlannedMeetings, a.PlannedVisits, a.PlannedCalls,
                a.PlannedTasks, a.PlannedOther, a.PlannedDatesCount, a.PlannedLateWindowCount,
                a.LatestPlanLabel ?? "", a.PlanningReviewStatus
            }
            : new object?[]
            {
                a.PersonName, "N/A", "N/A", "N/A", "N/A", "N/A", "N/A", "N/A", "N/A", "", "No schedule source supplied"
            }).ToList());
    }

    private static void BuildDataChecksSheet(XLWorkbook wb, CrmActivityReportDto r, string windowText)
    {
        var ws = CreateBrandedSheet(wb, "Data Checks", Gold, "Source data checks", windowText, 7);
        ws.Range(3, 1, 3, 7).Merge().Value =
            $"Original audit rows: {r.OriginalAuditRows:N0} | Excluded by Done By: {r.ExcludedAuditRows:N0} | Analyzed: {r.AnalyzedAuditRows:N0} | Unattributed: {r.UnattributedAuditRows:N0}";
        ws.Range(3, 1, 3, 7).Style.Fill.SetBackgroundColor(GoldWash).Font.SetFontSize(9).Font.SetFontColor(GoldInk);

        string[] headers = ["Level", "Source", "Record No.", "Field", "Observed Value", "What Needs Review", "Suggested Next Step"];
        WriteTable(ws, 5, headers, r.DataChecks.Select(d => new object?[]
        {
            d.Level, d.Source, d.RecordNumber, d.Field, d.ObservedValue, d.WhatNeedsReview, d.SuggestedNextStep
        }).ToList());
    }

    private static void BuildGuideSheet(XLWorkbook wb, CrmActivityReportDto r, string windowText)
    {
        var ws = CreateBrandedSheet(wb, "Guide", Gold, "Start here | Reading the report", windowText, 6);
        string[] notes =
        [
            "1. Done By is the actor who performed the audited change (not necessarily the current task/deal owner).",
            "2. Call/Talk KPI accepts Added Call/Calls or Event/Events rows PLUS Added/Updated rows with standalone word 'Visit' in Record Name.",
            "3. Rolling 15-minute logging bursts for the same business identity share 1 KPI credit; later bursts count again.",
            $"4. Policy stage reference: {r.TargetStageLabel}",
            "5. Missing schedule source means NOT ASSESSABLE, never 'zero plotted itinerary'."
        ];
        for (var i = 0; i < notes.Length; i++)
        {
            ws.Range(4 + i, 1, 4 + i, 6).Merge().Value = notes[i];
            ws.Range(4 + i, 1, 4 + i, 6).Style.Fill.SetBackgroundColor(i % 2 == 0 ? LightGray : GoldWash).Font.SetFontSize(9.5);
        }
    }

    private static void BuildPersonSheet(XLWorkbook wb, CrmActivityReportDto r, CrmActorSummaryDto a, string windowText)
    {
        var ws = CreateBrandedSheet(wb, SanitizeSheetName(wb, a.PersonName), Purple, $"{a.PersonName} | KPI evidence dashboard", windowText, 10);
        WriteKpi(ws, 1, 4, "PERIOD EVENTS", a.PeriodEvents, $"Active dates: {a.ActiveDatesCount}");
        WriteKpi(ws, 4, 4, "ACTIVITY CHANGES", a.ActivityChanges, a.ActivityReviewStatus);
        WriteKpi(ws, 7, 4, "CALL / TALK KPI", a.DistinctTalkKpi, a.TalkKpiStatus);

        var personEvents = r.PeriodEvents
            .Where(e => string.Equals(e.DoneBy, a.PersonName, StringComparison.OrdinalIgnoreCase))
            .Select(e => new object?[]
            {
                e.AuditedTimeLabel, e.Action, e.Module, e.RecordName,
                e.RelatedName, e.AccountName, e.IsCoreActivity ? "Yes" : "No", e.TalkKpiStatus
            }).ToList();

        WriteTable(ws, 8,
            ["Audited Time", "Action", "Module", "Record Name", "Related Name", "Account Name", "Core", "Call/Talk KPI Status"],
            personEvents);
    }

    private static IXLWorksheet CreateBrandedSheet(XLWorkbook wb, string name, XLColor tabColor, string title, string subtitle, int cols)
    {
        var ws = wb.Worksheets.Add(name);
        ws.SetTabColor(tabColor);
        ws.ShowGridLines = false;
        ws.Style.Font.SetFontName("Segoe UI").Font.SetFontSize(10).Font.SetFontColor(Navy);
        ws.Cell(1, 1).Value = title;
        ws.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(18).Font.SetFontColor(Navy);
        ws.Cell(2, 1).Value = subtitle;
        ws.Cell(2, 1).Style.Font.SetFontSize(9.5).Font.SetFontColor(XLColor.FromHtml("#57505E"));
        ws.Range(2, 1, 2, cols).Style.Border.SetBottomBorder(XLBorderStyleValues.Medium).Border.SetBottomBorderColor(Gold);
        return ws;
    }

    private static void WriteKpi(IXLWorksheet ws, int col, int row, string label, int value, string note)
    {
        var card = ws.Range(row, col, row + 1, col + 2);
        card.Style.Fill.SetBackgroundColor(XLColor.White)
            .Border.SetOutsideBorder(XLBorderStyleValues.Thin).Border.SetOutsideBorderColor(Border)
            .Border.SetTopBorder(XLBorderStyleValues.Medium).Border.SetTopBorderColor(Purple);
        ws.Cell(row, col).Value = label;
        ws.Cell(row, col).Style.Font.SetBold().Font.SetFontSize(8.5);
        ws.Cell(row, col + 2).Value = value;
        ws.Cell(row, col + 2).Style.Font.SetBold().Font.SetFontSize(16).Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
        ws.Cell(row + 1, col).Value = CrmTextAndDateRules.GuardFormula(note);
        ws.Cell(row + 1, col).Style.Font.SetFontSize(8);
    }

    private static void WriteTable(IXLWorksheet ws, int startRow, string[] headers, List<object?[]> rows)
    {
        for (var c = 0; c < headers.Length; c++)
        {
            ws.Cell(startRow, c + 1).Value = headers[c];
            ws.Column(c + 1).Width = Math.Max(15, Math.Min(38, headers[c].Length + 8));
        }
        ws.Range(startRow, 1, startRow, headers.Length).Style
            .Fill.SetBackgroundColor(Lavender).Font.SetBold().Font.SetFontSize(9).Font.SetFontColor(Navy)
            .Border.SetBottomBorder(XLBorderStyleValues.Thin).Border.SetBottomBorderColor(Border);

        for (var r = 0; r < rows.Count; r++)
        {
            for (var c = 0; c < headers.Length; c++)
            {
                var cell = ws.Cell(startRow + 1 + r, c + 1);
                var val = c < rows[r].Length ? rows[r][c] : null;
                if (val is int i) cell.Value = i;
                else cell.Value = CrmTextAndDateRules.GuardFormula(Convert.ToString(val, CultureInfo.InvariantCulture));
            }
        }
        if (rows.Count > 0) ws.Range(startRow, 1, startRow + rows.Count, headers.Length).SetAutoFilter();
    }

    private static string SanitizeSheetName(XLWorkbook wb, string raw)
    {
        char[] bad = [':', '\\', '/', '?', '*', '[', ']'];
        var clean = bad.Aggregate(raw.Trim(), (acc, ch) => acc.Replace(ch, '_'));
        if (string.IsNullOrWhiteSpace(clean)) clean = "Person";
        if (clean.Length > 28) clean = clean[..28];
        var candidate = clean;
        var n = 2;
        while (wb.Worksheets.Any(w => string.Equals(w.Name, candidate, StringComparison.OrdinalIgnoreCase)))
            candidate = $"{clean[..Math.Min(clean.Length, 25)]}_{n++}";
        return candidate;
    }
}
