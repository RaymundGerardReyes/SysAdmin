using ClosedXML.Excel;

namespace EduQuest.Infrastructure.Reporting.CrmIntelligence;

/// <summary>
/// Shared EduQuest Purple/Gold Excel styling tokens and helper primitives for CRM workbooks.
/// </summary>
internal static class CrmXlsxPalette
{
    public static readonly XLColor Purple = XLColor.FromHtml("#7A159D");
    public static readonly XLColor Gold = XLColor.FromHtml("#C29D24");
    public static readonly XLColor Navy = XLColor.FromHtml("#39164B");
    public static readonly XLColor GoldInk = XLColor.FromHtml("#694A00");
    public static readonly XLColor GoldWash = XLColor.FromHtml("#FFF9E8");
    public static readonly XLColor Lavender = XLColor.FromHtml("#F5EDF9");
    public static readonly XLColor Gray = XLColor.FromHtml("#57505E");
    public static readonly XLColor LightGray = XLColor.FromHtml("#F6F5F8");
    public static readonly XLColor Border = XLColor.FromHtml("#DDD8E2");
    public static readonly XLColor Green = XLColor.FromHtml("#15644B");
    public static readonly XLColor GreenWash = XLColor.FromHtml("#EFF9F5");
    public static readonly XLColor Red = XLColor.FromHtml("#942533");
    public static readonly XLColor RedWash = XLColor.FromHtml("#FDF1F3");
    public static readonly XLColor PaleBlue = XLColor.FromHtml("#EFF4FB");

    public static void RenderMetricCard(IXLWorksheet ws, int leftCol, int topRow, string label, int value, string note, string mode)
    {
        var (fill, accent, ink) = mode switch
        {
            "GOLD" => (GoldWash, Gold, GoldInk),
            "GREEN" => (GreenWash, Green, Green),
            _ => (XLColor.White, Purple, Navy)
        };

        var card = ws.Range(topRow, leftCol, topRow + 1, leftCol + 1);
        card.Style.Fill.SetBackgroundColor(fill)
            .Border.SetOutsideBorder(XLBorderStyleValues.Thin).Border.SetOutsideBorderColor(Border)
            .Border.SetTopBorder(XLBorderStyleValues.Medium).Border.SetTopBorderColor(accent);

        ws.Cell(topRow, leftCol).Value = label;
        ws.Cell(topRow, leftCol).Style.Font.SetBold().Font.SetFontSize(9).Font.SetFontColor(Gray);
        ws.Cell(topRow, leftCol + 1).Value = value;
        ws.Cell(topRow, leftCol + 1).Style.Font.SetBold().Font.SetFontSize(18).Font.SetFontColor(ink)
            .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
        ws.Cell(topRow + 1, leftCol).Value = note;
        ws.Cell(topRow + 1, leftCol).Style.Font.SetFontSize(8.5).Font.SetFontColor(Gray);
        ws.Row(topRow).Height = 24;
        ws.Row(topRow + 1).Height = 19;
    }

    public static void StyleBadge(IXLCell cell, (XLColor Fill, XLColor Ink) colors) =>
        cell.Style.Fill.SetBackgroundColor(colors.Fill).Font.SetBold().Font.SetFontSize(9).Font.SetFontColor(colors.Ink);

    public static void WritePair(IXLWorksheet ws, int row, int col, string label, int val)
    {
        ws.Cell(row, col).Value = label;
        ws.Cell(row, col).Style.Font.SetFontSize(8.5).Font.SetFontColor(Gray);
        ws.Cell(row, col + 1).Value = val;
        ws.Cell(row, col + 1).Style.Font.SetBold().Font.SetFontSize(11)
            .Alignment.SetHorizontal(XLAlignmentHorizontalValues.Right);
    }
}
