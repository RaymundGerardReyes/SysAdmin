namespace EduQuest.Infrastructure.Reporting.CrmIntelligence;

internal sealed record RawAuditCandidateRow(
    int SourceRow,
    string DoneBy,
    string Action,
    string Module,
    string RecordName,
    string RelatedModule,
    string RelatedName,
    DateTime AuditedAt);

/// <summary>
/// Port of EQAL v7.14 Call/Talk KPI eligibility, business-identity resolution (including
/// Event school-visit alias consolidation), and 15-minute rolling burst deduplication.
/// </summary>
internal static class TalkKpiBurstClassifier
{
    public const int BurstMinutes = 15;

    private static readonly HashSet<string> AdminModules = new(StringComparer.OrdinalIgnoreCase)
    {
        "fields", "standard field", "custom field", "profile", "role", "user", "custom view",
        "analytics component", "analytics", "auditlog", "workflowrule", "extension", "section", "companydetails"
    };

    private static readonly HashSet<string> TagActions = new(StringComparer.OrdinalIgnoreCase)
    {
        "added tags", "created tags", "updated tags", "removed tags"
    };

    public static string ClassifyActivityGroup(string rawModule) =>
        rawModule.Trim().ToLowerInvariant() switch
        {
            "task" or "tasks" => "Task",
            "call" or "calls" => "Call",
            "event" or "events" or "meeting" or "meetings" => "Meeting",
            "note" or "notes" => "Note",
            "email" or "emails" => "Email",
            "pipeline" or "pipelines" or "deal" or "deals" => "Pipeline",
            _ => "Other"
        };

    public static string ClassifyActionGroup(string rawAction, string rawModule)
    {
        var a = rawAction.Trim().ToLowerInvariant();
        var m = rawModule.Trim().ToLowerInvariant();

        if (AdminModules.Contains(m) ||
            a.Contains("export", StringComparison.Ordinal) ||
            a.Contains("download", StringComparison.Ordinal) ||
            a.StartsWith("layout", StringComparison.Ordinal) ||
            a.StartsWith("apiname", StringComparison.Ordinal) ||
            a.StartsWith("createdfield", StringComparison.Ordinal) ||
            a.StartsWith("addedfield", StringComparison.Ordinal) ||
            a.StartsWith("removedfld", StringComparison.Ordinal) ||
            a.StartsWith("deleted option", StringComparison.Ordinal) ||
            a.StartsWith("module ", StringComparison.Ordinal) ||
            a.StartsWith("section ", StringComparison.Ordinal) ||
            a.StartsWith("subform ", StringComparison.Ordinal) ||
            a.StartsWith("custommodule", StringComparison.Ordinal))
        {
            return "Admin / export";
        }

        if (TagActions.Contains(a)) return "Other action";
        if (a == "added" || a.StartsWith("added ", StringComparison.Ordinal)) return "Added";
        if (a == "updated" || a.StartsWith("updated ", StringComparison.Ordinal)) return "Updated";
        if (a == "deleted" || a.StartsWith("deleted ", StringComparison.Ordinal)) return "Deleted";
        if (a is "mailsent" or "sent") return "Sent";
        if (a.StartsWith("recurring", StringComparison.Ordinal)) return "Recurring";
        if (a is "closed" or "lost" or "completed" or "reopened") return "State change";
        if (a == "wfrecordcreate") return "Automated creation";
        return "Other action";
    }

    public static bool IsCoreActivity(string activityGroup, string actionGroup) =>
        activityGroup is "Task" or "Call" or "Meeting" or "Note" &&
        actionGroup is "Added" or "Updated" or "Recurring" or "State change";

    public static bool IsTalkKpiModule(string rawModule) =>
        rawModule.Trim().ToLowerInvariant() is "call" or "calls" or "event" or "events";

    public static bool RecordNameHasVisit(string recordName) =>
        CrmTextAndDateRules.HasStandaloneWord(recordName, "visit");

    public static bool IsPotentialSource(string rawModule, string recordName) =>
        IsTalkKpiModule(rawModule) || RecordNameHasVisit(recordName);

    public static bool IsEligibleSource(string rawModule, string rawAction, string recordName)
    {
        var actionGroup = ClassifyActionGroup(rawAction, rawModule);
        if (RecordNameHasVisit(recordName) && actionGroup is "Added" or "Updated")
            return true;

        return IsTalkKpiModule(rawModule) && actionGroup == "Added";
    }

    public static string BuildIdentityKey(
        string actorName,
        string rawModule,
        string recordName,
        string relatedModule,
        string relatedName,
        int sourceRow)
    {
        var actorKey = CrmTextAndDateRules.NormalizePersonName(actorName).ToLowerInvariant();
        if (actorKey.Length == 0) actorKey = "(blank done by)";

        var moduleKey = CrmTextAndDateRules.NormalizePersonName(rawModule).ToLowerInvariant();
        var recordKey = CrmTextAndDateRules.NormalizePersonName(recordName).ToLowerInvariant();
        var relModKey = CrmTextAndDateRules.NormalizePersonName(relatedModule).ToLowerInvariant();
        var relNameKey = CrmTextAndDateRules.NormalizePersonName(relatedName).ToLowerInvariant();

        string identity;
        if (moduleKey is "call" or "calls")
        {
            identity = relNameKey.Length > 0
                ? $"call|{relModKey}|{relNameKey}"
                : recordKey.Length > 0
                    ? $"callrecord|{recordKey}"
                    : $"callsource|{sourceRow}";
        }
        else if (moduleKey is "event" or "events")
        {
            if (RecordNameHasVisit(recordName) && relNameKey.Length > 0)
                identity = $"schoolvisit|{relModKey}|{relNameKey}";
            else if (recordKey.Length > 0)
                identity = $"eventrecord|{recordKey}|{relModKey}|{relNameKey}";
            else if (relNameKey.Length > 0)
                identity = $"eventrelated|{relModKey}|{relNameKey}";
            else
                identity = $"eventsource|{sourceRow}";
        }
        else if (RecordNameHasVisit(recordName))
        {
            identity = relNameKey.Length > 0
                ? $"visitrecord|{recordKey}|{relModKey}|{relNameKey}"
                : $"visitrecord|{recordKey}";
        }
        else
        {
            identity = recordKey.Length > 0
                ? $"record|{moduleKey}|{recordKey}|{relModKey}|{relNameKey}"
                : $"source|{sourceRow}";
        }

        return $"{actorKey}|{identity}";
    }

    public static Dictionary<int, string> BuildStatusMap(IReadOnlyList<RawAuditCandidateRow> inPeriodRows)
    {
        var statusByRow = new Dictionary<int, string>();
        var eligible = new List<(string Identity, DateTime Stamp, int SourceRow)>();

        foreach (var row in inPeriodRows)
        {
            if (!IsPotentialSource(row.Module, row.RecordName)) continue;

            if (!IsEligibleSource(row.Module, row.Action, row.RecordName))
            {
                statusByRow[row.SourceRow] = RecordNameHasVisit(row.RecordName)
                    ? "NOT COUNTED - Record Name contains Visit but KPI credit requires source Action = Added or Updated"
                    : "NOT COUNTED - Call/Talk KPI requires source Action = Added for Call/Event rows";
            }
            else
            {
                var identity = BuildIdentityKey(
                    row.DoneBy, row.Module, row.RecordName, row.RelatedModule, row.RelatedName, row.SourceRow);
                eligible.Add((identity, row.AuditedAt, row.SourceRow));
            }
        }

        // Sort newest to oldest; tie-break by earlier source row so newest visible row gets credit.
        var sorted = eligible
            .OrderByDescending(x => x.Stamp)
            .ThenBy(x => x.SourceRow)
            .ToArray();

        var lastStampByIdentity = new Dictionary<string, DateTime>(StringComparer.Ordinal);
        foreach (var item in sorted)
        {
            if (!lastStampByIdentity.TryGetValue(item.Identity, out var prevStamp))
            {
                statusByRow[item.SourceRow] = $"COUNTED - first eligible Call/Event/Visit row in {BurstMinutes}-minute KPI burst";
            }
            else
            {
                var gapMinutes = (prevStamp - item.Stamp).TotalMinutes;
                statusByRow[item.SourceRow] = gapMinutes >= 0d && gapMinutes <= BurstMinutes
                    ? $"NOT COUNTED - same Call/Talk/Visit identity within {BurstMinutes}-minute logging burst"
                    : "COUNTED - new eligible Call/Event/Visit KPI burst after time gap";
            }

            lastStampByIdentity[item.Identity] = item.Stamp;
        }

        return statusByRow;
    }

    public static bool IsCountedStatus(string status) =>
        status.StartsWith("COUNTED", StringComparison.Ordinal);
}
