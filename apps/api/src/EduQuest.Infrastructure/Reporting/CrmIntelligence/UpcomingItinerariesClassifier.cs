using EduQuest.Application.Abstractions.Reporting;

namespace EduQuest.Infrastructure.Reporting.CrmIntelligence;

/// <summary>
/// Header alias discovery, task status/type classifiers, notes builder, and source-check factory
/// for the Upcoming Itineraries (EQUI_* v2.6) engine.
/// </summary>
internal static class UpcomingItinerariesClassifier
{
    public sealed record HeaderColumns(
        int TaskId,
        int Owner,
        int Subject,
        int DueDate,
        int Status,
        int RelatedTo,
        int Contact,
        int Description,
        int Priority,
        int Reminder,
        int Repeat,
        int Tag);

    private static readonly string[] TaskIdAliases = ["task id", "activity id", "record id", "id"];
    private static readonly string[] OwnerAliases = ["task owner", "owner", "activity owner", "assigned to", "assignee"];
    private static readonly string[] SubjectAliases = ["subject", "task subject", "task name", "title", "activity name"];
    private static readonly string[] DueAliases = ["due date", "task due date", "due", "due on", "planned date", "scheduled date"];
    private static readonly string[] StatusAliases = ["status", "task status", "state"];
    private static readonly string[] RelatedAliases = ["related to", "related name", "account name", "school", "account", "company"];
    private static readonly string[] ContactAliases = ["contact name", "contact"];
    private static readonly string[] DescAliases = ["description", "details", "notes"];
    private static readonly string[] PriorityAliases = ["priority"];
    private static readonly string[] ReminderAliases = ["reminder"];
    private static readonly string[] RepeatAliases = ["repeat", "recurrence"];
    private static readonly string[] TagAliases = ["tag", "tags"];

    private static readonly HashSet<string> ClosedStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "completed", "complete", "closed", "cancelled", "canceled", "done", "held", "not held"
    };

    private static readonly HashSet<string> OpenStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "not started", "in progress", "open", "scheduled", "planned", "pending", "deferred", "waiting", "active"
    };

    public static bool TryDiscoverHeader(
        IReadOnlyList<IReadOnlyList<string>> rows,
        out int headerIndex,
        out HeaderColumns cols)
    {
        var limit = Math.Min(rows.Count, 100);
        for (var r = 0; r < limit; r++)
        {
            var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var row = rows[r];
            for (var c = 0; c < Math.Min(row.Count, 80); c++)
            {
                var label = CrmTextAndDateRules.CanonicalHeader(row[c]);
                if (label.Length > 0 && !map.ContainsKey(label)) map[label] = c;
            }

            var owner = ResolveCol(map, OwnerAliases);
            var subject = ResolveCol(map, SubjectAliases);
            var due = ResolveCol(map, DueAliases);
            var status = ResolveCol(map, StatusAliases);
            if (owner >= 0 && subject >= 0 && due >= 0 && status >= 0)
            {
                headerIndex = r;
                cols = new HeaderColumns(
                    ResolveCol(map, TaskIdAliases), owner, subject, due, status,
                    ResolveCol(map, RelatedAliases), ResolveCol(map, ContactAliases),
                    ResolveCol(map, DescAliases), ResolveCol(map, PriorityAliases),
                    ResolveCol(map, ReminderAliases), ResolveCol(map, RepeatAliases),
                    ResolveCol(map, TagAliases));
                return true;
            }
        }

        headerIndex = -1;
        cols = default!;
        return false;
    }

    public static string ClassifyStatusGroup(string raw)
    {
        var s = raw.Trim();
        if (ClosedStatuses.Contains(s)) return "CLOSED";
        if (OpenStatuses.Contains(s)) return "OPEN";
        return "UNKNOWN";
    }

    public static string ClassifyItineraryType(string subject, string description)
    {
        var combined = $"{subject} {description}".Trim();
        if (CrmTextAndDateRules.HasStandaloneWord(combined, "visit") ||
            CrmTextAndDateRules.HasPhrase(combined, "school visit") ||
            CrmTextAndDateRules.HasPhrase(combined, "client visit"))
            return "Visit";
        if (CrmTextAndDateRules.HasStandaloneWord(combined, "meeting") ||
            CrmTextAndDateRules.HasStandaloneWord(combined, "meet") ||
            CrmTextAndDateRules.HasStandaloneWord(combined, "appointment"))
            return "Meeting";
        if (CrmTextAndDateRules.HasStandaloneWord(combined, "call") ||
            CrmTextAndDateRules.HasStandaloneWord(combined, "calling"))
            return "Call";
        if (CrmTextAndDateRules.HasPhrase(combined, "follow up") ||
            CrmTextAndDateRules.HasPhrase(combined, "follow-up") ||
            CrmTextAndDateRules.HasStandaloneWord(combined, "followup"))
            return "Follow-up";
        if (CrmTextAndDateRules.HasStandaloneWord(combined, "presentation") ||
            CrmTextAndDateRules.HasStandaloneWord(combined, "demo") ||
            CrmTextAndDateRules.HasStandaloneWord(combined, "orientation"))
            return "Presentation / Orientation";
        if (CrmTextAndDateRules.HasStandaloneWord(combined, "delivery") ||
            CrmTextAndDateRules.HasStandaloneWord(combined, "collect") ||
            CrmTextAndDateRules.HasStandaloneWord(combined, "collection"))
            return "Field Transaction";
        return "Other Task";
    }

    public static string BuildNotes(string desc, string reminder, string repeat, string tag)
    {
        var parts = new List<string>(4);
        if (!string.IsNullOrWhiteSpace(desc)) parts.Add(desc.Trim());
        if (!string.IsNullOrWhiteSpace(reminder)) parts.Add($"Reminder: {reminder.Trim()}");
        if (!string.IsNullOrWhiteSpace(repeat)) parts.Add($"Repeat: {repeat.Trim()}");
        if (!string.IsNullOrWhiteSpace(tag)) parts.Add($"Tag: {tag.Trim()}");
        return string.Join(" | ", parts);
    }

    public static UpcomingItinerarySourceCheckDto BuildCheck(int row, string owner, string check, string val)
    {
        var action = check switch
        {
            "Invalid Due Date" => "Correct the Due Date in the source/export, then regenerate.",
            "Blank Task Owner" => "Assign the correct Task Owner before treating this as an itinerary.",
            "Unrecognized Status" => "Confirm whether this status is open or closed, then update the status rule if needed.",
            "Duplicate source record" => "Check whether the export contains duplicate copies of the same source record.",
            _ => "Review the source row."
        };
        return new UpcomingItinerarySourceCheckDto("REVIEW", row, owner, check, val, action);
    }

    public static string Field(IReadOnlyList<string> row, int index) =>
        index >= 0 && index < row.Count ? row[index].Trim() : string.Empty;

    public static bool RowHasContent(IReadOnlyList<string> row) =>
        row.Any(cell => !string.IsNullOrWhiteSpace(cell));

    private static int ResolveCol(Dictionary<string, int> map, string[] aliases)
    {
        foreach (var alias in aliases)
        {
            if (map.TryGetValue(alias, out var idx)) return idx;
        }
        return -1;
    }
}
