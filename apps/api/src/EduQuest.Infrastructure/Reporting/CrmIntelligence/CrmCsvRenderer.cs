using System.Globalization;
using System.Text;
using EduQuest.Application.Abstractions.Reporting;

namespace EduQuest.Infrastructure.Reporting.CrmIntelligence;

/// <summary>
/// RFC-4180 UTF-8 BOM CSV exporter for filtered CRM Upcoming Itineraries and Activity/Talk KPI reports.
/// </summary>
internal static class CrmCsvRenderer
{
    public static byte[] RenderItineraries(UpcomingItinerariesReportDto report)
    {
        var purposeMap = report.DiscoveredActors
            .ToDictionary(a => a.CrmName, a => a.PurposeTag, StringComparer.OrdinalIgnoreCase);

        var sb = new StringBuilder(4096);
        sb.AppendLine("Task Owner,Purpose,Due Date,Type,Subject,Related To,Contact,Priority,Status,Notes");

        foreach (var sec in report.OwnerSections)
        {
            var purpose = purposeMap.GetValueOrDefault(sec.TaskOwner, string.Empty);
            foreach (var item in sec.Items)
            {
                AppendRow(sb, [
                    sec.TaskOwner,
                    purpose,
                    item.DueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    item.ItineraryType,
                    item.Subject,
                    item.RelatedTo,
                    item.ContactName,
                    item.Priority,
                    item.Status,
                    item.Notes
                ]);
            }
        }

        return WithUtf8Bom(sb.ToString());
    }

    public static byte[] RenderActivitySummary(CrmActivityReportDto report)
    {
        var purposeMap = report.DiscoveredActors
            .ToDictionary(a => a.CrmName, a => a.PurposeTag, StringComparer.OrdinalIgnoreCase);

        var sb = new StringBuilder(4096);
        sb.AppendLine("Done By,Purpose,Distinct Talk KPI,Activity Edits,Period Actions,Active Days,Calls,Meetings,Tasks,Notes,Activity Review Status,Schedule Review Status,Planned Count");

        foreach (var actor in report.Actors)
        {
            var purpose = purposeMap.GetValueOrDefault(actor.PersonName, string.Empty);
            AppendRow(sb, [
                actor.PersonName,
                purpose,
                actor.DistinctTalkKpi.ToString(CultureInfo.InvariantCulture),
                actor.ActivityChanges.ToString(CultureInfo.InvariantCulture),
                actor.PeriodEvents.ToString(CultureInfo.InvariantCulture),
                actor.ActiveDatesCount.ToString(CultureInfo.InvariantCulture),
                actor.CallEvents.ToString(CultureInfo.InvariantCulture),
                actor.MeetingEvents.ToString(CultureInfo.InvariantCulture),
                actor.TaskEvents.ToString(CultureInfo.InvariantCulture),
                actor.NoteEvents.ToString(CultureInfo.InvariantCulture),
                actor.ActivityReviewStatus,
                actor.PlanningReviewStatus,
                actor.PlannedCount.ToString(CultureInfo.InvariantCulture)
            ]);
        }

        return WithUtf8Bom(sb.ToString());
    }

    public static byte[] SerializeRawSheetToCsv(IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows)
    {
        var sb = new StringBuilder(4096);
        AppendRawRow(sb, headers);
        foreach (var row in rows) AppendRawRow(sb, row);
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static void AppendRow(StringBuilder sb, IReadOnlyList<string> fields)
    {
        for (var i = 0; i < fields.Count; i++)
        {
            if (i > 0) sb.Append(',');
            var safe = CrmTextAndDateRules.GuardFormula(fields[i] ?? string.Empty);
            sb.Append(EscapeCsv(safe));
        }
        sb.Append("\r\n");
    }

    private static void AppendRawRow(StringBuilder sb, IReadOnlyList<string> fields)
    {
        for (var i = 0; i < fields.Count; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append(EscapeCsv(fields[i] ?? string.Empty));
        }
        sb.Append("\r\n");
    }

    private static string EscapeCsv(string value)
    {
        if (value.IndexOfAny([',', '"', '\r', '\n']) < 0) return value;
        return $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }

    private static byte[] WithUtf8Bom(string content)
    {
        var bom = Encoding.UTF8.GetPreamble();
        var body = Encoding.UTF8.GetBytes(content);
        var result = new byte[bom.Length + body.Length];
        Buffer.BlockCopy(bom, 0, result, 0, bom.Length);
        Buffer.BlockCopy(body, 0, result, bom.Length, body.Length);
        return result;
    }
}
