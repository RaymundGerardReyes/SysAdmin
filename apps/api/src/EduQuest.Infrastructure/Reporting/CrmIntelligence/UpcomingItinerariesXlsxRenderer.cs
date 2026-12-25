using ClosedXML.Excel;
using EduQuest.Application.Abstractions.Reporting;
using static EduQuest.Infrastructure.Reporting.CrmIntelligence.CrmXlsxPalette;

namespace EduQuest.Infrastructure.Reporting.CrmIntelligence;

/// <summary>
/// Renders the one-sheet "Upcoming Itineraries" Excel workbook using the EduQuest Purple/Gold design system.
/// </summary>
internal static class UpcomingItinerariesXlsxRenderer
{
    public static byte[] Render(UpcomingItinerariesReportDto report)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Upcoming Itineraries");
        ws.SetTabColor(Purple);
        ws.ShowGridLines = false;
        ws.Style.Font.SetFontName("Segoe UI").Font.SetFontSize(10).Font.SetFontColor(Navy);

        int[] widths = [15, 22, 36, 31, 25, 13, 16, 42];
        for (var c = 0; c < widths.Length; c++) ws.Column(c + 1).Width = widths[c];

        RenderTopArea(ws, report);

        var row = 11;
        if (report.OwnerSections.Count == 0)
        {
            var emptyRange = ws.Range(row, 1, row + 2, 8);
            emptyRange.Merge();
            ws.Cell(row, 1).Value = $"No open/active itinerary tasks were found between {report.WindowLabel}.";
            emptyRange.Style.Fill.SetBackgroundColor(LightGray)
                .Font.SetBold().Font.SetFontColor(Gray)
                .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center)
                .Alignment.SetVertical(XLAlignmentVerticalValues.Center)
                .Border.SetOutsideBorder(XLBorderStyleValues.Thin).Border.SetOutsideBorderColor(Border);
            row += 4;
        }
        else
        {
            foreach (var section in report.OwnerSections)
            {
                RenderOwnerBand(ws, row++, section);
                RenderItineraryHeader(ws, row++);
                foreach (var item in section.Items) RenderItineraryRow(ws, row++, item);
                ws.Row(row++).Height = 9;
            }
        }

        RenderSourceReview(ws, row + 1, report);

        ws.SheetView.FreezeRows(10);
        ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        ws.PageSetup.PaperSize = XLPaperSize.A3Paper;
        ws.PageSetup.AdjustTo(95);

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    private static void RenderTopArea(IXLWorksheet ws, UpcomingItinerariesReportDto report)
    {
        ws.Range("A1:H1").Style.Border.SetBottomBorder(XLBorderStyleValues.Medium).Border.SetBottomBorderColor(Gold);
        ws.Cell(1, 1).Value = "Upcoming itineraries";
        ws.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(22).Font.SetFontColor(Navy);
        ws.Cell(1, 8).Value = "EDUQUEST";
        ws.Cell(1, 8).Style.Font.SetBold().Font.SetFontSize(10).Font.SetFontColor(Purple)
            .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
        ws.Row(1).Height = 32;

        ws.Cell(2, 1).Value = report.WindowLabel;
        ws.Range("A2:H2").Style.Font.SetFontColor(Gray);
        ws.Cell(2, 8).Value = "Planning view";
        ws.Cell(2, 8).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);

        ws.Cell(3, 1).Value = $"Source: {CrmTextAndDateRules.GuardFormula(report.SourceLabel)}";
        ws.Cell(3, 8).Value = "Open / active tasks only";
        ws.Cell(3, 8).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
        ws.Range("A3:H3").Style.Fill.SetBackgroundColor(LightGray).Font.SetFontSize(9).Font.SetFontColor(Gray)
            .Border.SetBottomBorder(XLBorderStyleValues.Thin).Border.SetBottomBorderColor(Border);

        RenderMetricCard(ws, 1, 5, "Upcoming plans", report.UpcomingPlansCount, "Eligible rows in window", "PURPLE");
        RenderMetricCard(ws, 3, 5, "Task owners", report.TaskOwnerCount, "Separate owner sections", "PURPLE");
        RenderMetricCard(ws, 5, 5, "Planned dates", report.PlannedDateCount, "Distinct Due Dates", "PURPLE");
        RenderMetricCard(ws, 7, 5, "Review items", report.ReviewItemCount,
            report.ReviewItemCount > 0 ? "See source review below" : "No blocking source flags",
            report.ReviewItemCount > 0 ? "GOLD" : "GREEN");

        ws.Range("A8:H8").Merge().Value =
            "How to read this sheet  |  1 Confirm the date window   2 Scan the Task Owner band   3 Read plans earliest to latest   4 Review source flags at the bottom";
        ws.Range("A8:H8").Style.Fill.SetBackgroundColor(Lavender).Font.SetFontSize(9).Font.SetFontColor(Navy)
            .Border.SetLeftBorder(XLBorderStyleValues.Medium).Border.SetLeftBorderColor(Purple)
            .Alignment.SetVertical(XLAlignmentVerticalValues.Center).Alignment.SetWrapText(true);
        ws.Row(8).Height = 28;

        ws.Range("A9:H9").Merge().Value =
            "Owner sections are sorted A-Z. Within each owner, itinerary rows are sorted by Due Date. Task Id and audit metadata are intentionally not displayed.";
        ws.Range("A9:H9").Style.Font.SetFontSize(9).Font.SetFontColor(Gray);
    }

    private static void RenderOwnerBand(IXLWorksheet ws, int row, UpcomingItineraryOwnerSectionDto sec)
    {
        var band = ws.Range(row, 1, row, 8);
        band.Style.Fill.SetBackgroundColor(Purple).Font.SetFontColor(XLColor.White)
            .Alignment.SetVertical(XLAlignmentVerticalValues.Center)
            .Border.SetBottomBorder(XLBorderStyleValues.Medium).Border.SetBottomBorderColor(Gold);

        ws.Cell(row, 1).Value = CrmTextAndDateRules.GuardFormula(sec.TaskOwner);
        ws.Cell(row, 1).Style.Font.SetBold().Font.SetFontSize(12.5);
        ws.Cell(row, 5).Value = $"{sec.PlanCount} {(sec.PlanCount == 1 ? "plan" : "plans")}";
        ws.Cell(row, 6).Value = $"{sec.DistinctDateCount} {(sec.DistinctDateCount == 1 ? "date" : "dates")}";
        ws.Cell(row, 7).Value = sec.DateSpanLabel;
        ws.Range(row, 5, row, 7).Style.Font.SetBold().Font.SetFontSize(9)
            .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
        ws.Cell(row, 8).Value = "Top ↑";
        ws.Cell(row, 8).Style.Font.SetBold().Font.SetFontSize(8.5)
            .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
        ws.Row(row).Height = 28;
    }

    private static void RenderItineraryHeader(IXLWorksheet ws, int row)
    {
        string[] headers = ["Due date", "Type", "Subject", "Related to", "Contact", "Priority", "Status", "Notes"];
        for (var c = 0; c < headers.Length; c++) ws.Cell(row, c + 1).Value = headers[c];
        ws.Range(row, 1, row, 8).Style.Fill.SetBackgroundColor(Lavender)
            .Font.SetBold().Font.SetFontSize(9).Font.SetFontColor(Navy)
            .Border.SetBottomBorder(XLBorderStyleValues.Thin).Border.SetBottomBorderColor(Border);
        ws.Row(row).Height = 23;
    }

    private static void RenderItineraryRow(IXLWorksheet ws, int row, UpcomingItineraryItemDto item)
    {
        ws.Cell(row, 1).Value = item.DueDate.ToDateTime(TimeOnly.MinValue);
        ws.Cell(row, 1).Style.DateFormat.Format = "ddd, dd mmm";
        ws.Cell(row, 1).Style.Font.SetBold();
        ws.Cell(row, 2).Value = item.ItineraryType;
        ws.Cell(row, 3).Value = CrmTextAndDateRules.GuardFormula(item.Subject);
        ws.Cell(row, 3).Style.Font.SetBold();
        ws.Cell(row, 4).Value = CrmTextAndDateRules.GuardFormula(item.RelatedTo);
        ws.Cell(row, 5).Value = CrmTextAndDateRules.GuardFormula(item.ContactName);
        ws.Cell(row, 6).Value = CrmTextAndDateRules.GuardFormula(item.Priority);
        ws.Cell(row, 7).Value = CrmTextAndDateRules.GuardFormula(item.Status);
        ws.Cell(row, 8).Value = CrmTextAndDateRules.GuardFormula(item.Notes);

        ws.Range(row, 1, row, 8).Style.Alignment.SetVertical(XLAlignmentVerticalValues.Top).Alignment.SetWrapText(true)
            .Border.SetBottomBorder(XLBorderStyleValues.Hair).Border.SetBottomBorderColor(Border);

        StyleBadge(ws.Cell(row, 2), item.ItineraryType.ToLowerInvariant() switch
        {
            "visit" or "presentation / orientation" => (Lavender, Purple),
            "meeting" => (PaleBlue, Navy),
            "call" => (GoldWash, GoldInk),
            "field transaction" => (GreenWash, Green),
            _ => (LightGray, Gray)
        });
        StyleBadge(ws.Cell(row, 6), item.Priority.ToLowerInvariant() switch
        {
            "highest" or "high" or "urgent" or "critical" => (RedWash, Red),
            "medium" or "normal" => (GoldWash, GoldInk),
            _ => (LightGray, Gray)
        });
        StyleBadge(ws.Cell(row, 7), item.Status.ToLowerInvariant() switch
        {
            "in progress" or "active" or "scheduled" or "planned" => (GreenWash, Green),
            "pending" or "deferred" or "waiting" => (GoldWash, GoldInk),
            _ => (LightGray, Navy)
        });
        ws.Row(row).Height = 32;
    }

    private static void RenderSourceReview(IXLWorksheet ws, int startRow, UpcomingItinerariesReportDto report)
    {
        var band = ws.Range(startRow, 1, startRow, 8);
        band.Style.Fill.SetBackgroundColor(GoldWash).Font.SetBold().Font.SetFontSize(11).Font.SetFontColor(GoldInk)
            .Border.SetTopBorder(XLBorderStyleValues.Medium).Border.SetTopBorderColor(Gold);
        ws.Cell(startRow, 1).Value = "Source review";
        ws.Cell(startRow, 8).Value = "Not a performance score";
        ws.Cell(startRow, 8).Style.Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);

        var s = report.SourceSummary;
        WritePair(ws, startRow + 1, 1, "Source rows", s.TotalSourceRows);
        WritePair(ws, startRow + 1, 3, "Included", s.IncludedRows);
        WritePair(ws, startRow + 1, 5, "Outside window", s.OutsideWindowRows);
        WritePair(ws, startRow + 1, 7, "Closed", s.ClosedRows);
        WritePair(ws, startRow + 2, 1, "Unknown status", s.UnknownStatusRows);
        WritePair(ws, startRow + 2, 3, "Invalid due date", s.InvalidDateRows);
        WritePair(ws, startRow + 2, 5, "Blank owner", s.BlankOwnerRows);
        WritePair(ws, startRow + 2, 7, "Excluded owner", s.ExcludedOwnerRows);
        WritePair(ws, startRow + 3, 1, "Duplicate records", s.DuplicateIdRows);

        var r = startRow + 5;
        if (report.SourceChecks.Count == 0)
        {
            ws.Cell(r, 1).Value = "No source-review items were generated.";
            ws.Range(r, 1, r, 8).Style.Fill.SetBackgroundColor(GreenWash).Font.SetBold().Font.SetFontColor(Green);
            return;
        }

        string[] headers = ["Source row", "Task owner", "Check", "Source value / note", "Recommended action"];
        for (var c = 0; c < headers.Length; c++) ws.Cell(r, c + 1).Value = headers[c];
        ws.Range(r, 1, r, 5).Style.Fill.SetBackgroundColor(Lavender).Font.SetBold().Font.SetFontSize(9);
        r++;

        foreach (var chk in report.SourceChecks)
        {
            ws.Cell(r, 1).Value = chk.SourceRow;
            ws.Cell(r, 2).Value = CrmTextAndDateRules.GuardFormula(chk.TaskOwner);
            ws.Cell(r, 3).Value = chk.CheckName;
            ws.Cell(r, 4).Value = CrmTextAndDateRules.GuardFormula(chk.SourceValueOrNote);
            ws.Cell(r, 5).Value = chk.RecommendedAction;
            ws.Range(r, 1, r, 5).Style.Font.SetFontSize(9).Alignment.SetWrapText(true)
                .Border.SetBottomBorder(XLBorderStyleValues.Thin).Border.SetBottomBorderColor(Border);
            r++;
        }
    }
}
