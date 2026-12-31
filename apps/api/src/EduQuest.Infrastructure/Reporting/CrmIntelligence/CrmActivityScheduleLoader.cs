using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Domain.Common;

namespace EduQuest.Infrastructure.Reporting.CrmIntelligence;

internal sealed class MutableActorStats(string displayName, bool isBlankActor)
{
    public string DisplayName { get; } = displayName;
    public bool IsBlankActor { get; } = isBlankActor;
    public int AllSourceEvents { get; set; }
    public int PeriodEvents { get; set; }
    public int CoreChanges { get; set; }
    public int DistinctTalkKpi { get; set; }
    public int TaskEvents { get; set; }
    public int CallEvents { get; set; }
    public int MeetingEvents { get; set; }
    public int NoteEvents { get; set; }
    public int EmailEvents { get; set; }
    public int PipelineEvents { get; set; }
    public int OtherEvents { get; set; }
    public int AddedCount { get; set; }
    public int UpdatedCount { get; set; }
    public int DeletedCount { get; set; }
    public int RepeatExtras { get; set; }
    public int AdminExportEvents { get; set; }
    public int BadDateCount { get; set; }
    public DateTime? LastCoreEdit { get; set; }
    public HashSet<DateOnly> ActiveDates { get; } = [];
    public HashSet<string> DistinctRecords { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> DistinctAccounts { get; } = new(StringComparer.OrdinalIgnoreCase);

    public int PlanCount { get; set; }
    public int PlanBadCount { get; set; }
    public int PlanLateCount { get; set; }
    public int PlanMeetings { get; set; }
    public int PlanVisits { get; set; }
    public int PlanCalls { get; set; }
    public int PlanTasks { get; set; }
    public int PlanOther { get; set; }
    public DateTime? PlanLast { get; set; }
    public HashSet<DateOnly> PlanDates { get; } = [];
}

internal static class CrmActivityScheduleLoader
{
    private static readonly string[] OwnerAliases = ["owner", "activity owner", "task owner", "assigned to"];
    private static readonly string[] SubjectAliases = ["subject", "activity name", "task name", "title"];
    private static readonly string[] DueAliases = ["scheduled start", "start time", "start date", "due date"];
    private static readonly string[] StatusAliases = ["status", "task status", "activity status"];
    private static readonly string[] TypeAliases = ["activity type", "type", "module"];
    private static readonly string[] RelatedAliases = ["related to", "account name", "school", "related name"];
    private static readonly string[] IdAliases = ["activity id", "task id", "record id", "id"];

    public static Result<(string SourceLabel, int ExcludedPlanRows, List<CrmPlannedItemDto> QualifiedPlans)> LoadOptionalSchedule(
        string fileName,
        byte[] content,
        DateOnly planningStart,
        DateOnly planningEnd,
        DateOnly gapStart,
        HashSet<string> excludedActors,
        Dictionary<string, MutableActorStats> actorsByKey,
        List<CrmDataCheckIssueDto> issues,
        int maxRows)
    {
        var readRes = CrmTabularFileReader.Read(fileName, content, maxRows);
        if (readRes.IsFailure) return readRes.Error;

        return LoadOptionalScheduleSheet(readRes.Value, planningStart, planningEnd, gapStart, excludedActors, actorsByKey, issues);
    }

    public static Result<(string SourceLabel, int ExcludedPlanRows, List<CrmPlannedItemDto> QualifiedPlans)> LoadOptionalScheduleSheet(
        CrmTabularSheet sheet,
        DateOnly planningStart,
        DateOnly planningEnd,
        DateOnly gapStart,
        HashSet<string> excludedActors,
        Dictionary<string, MutableActorStats> actorsByKey,
        List<CrmDataCheckIssueDto> issues)
    {
        var limit = Math.Min(sheet.Rows.Count, 25);
        int headerIdx = -1;
        Dictionary<string, int> map = [];

        for (var r = 0; r < limit; r++)
        {
            var candidate = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (var c = 0; c < Math.Min(sheet.Rows[r].Count, 40); c++)
            {
                var h = CrmTextAndDateRules.CanonicalHeader(sheet.Rows[r][c]);
                if (h.Length > 0 && !candidate.ContainsKey(h)) candidate[h] = c;
            }

            if (Col(candidate, OwnerAliases) >= 0 && Col(candidate, SubjectAliases) >= 0 &&
                Col(candidate, DueAliases) >= 0 && Col(candidate, StatusAliases) >= 0)
            {
                headerIdx = r;
                map = candidate;
                break;
            }
        }

        if (headerIdx < 0)
        {
            return Error.Validation("SCHEDULE_HEADERS_MISSING",
                "Optional schedule file lacks required headers: Owner, Subject, Scheduled Start/Due Date, and Status.");
        }

        int cOwn = Col(map, OwnerAliases), cSubj = Col(map, SubjectAliases), cDue = Col(map, DueAliases);
        int cStat = Col(map, StatusAliases), cType = Col(map, TypeAliases), cRel = Col(map, RelatedAliases), cId = Col(map, IdAliases);
        var defaultKind = map.ContainsKey("task owner") || map.ContainsKey("due date") ? "Task" : "Other";

        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        var qualifiedPlans = new List<CrmPlannedItemDto>();
        var excludedRows = 0;

        for (var r = headerIdx + 1; r < sheet.Rows.Count; r++)
        {
            var row = sheet.Rows[r];
            if (!row.Any(v => !string.IsNullOrWhiteSpace(v))) continue;

            var owner = CrmTextAndDateRules.NormalizePersonName(At(row, cOwn));
            if (owner.Length > 0 && excludedActors.Contains(owner))
            {
                excludedRows++;
                continue;
            }

            var recNo = r + 1;
            var id = At(row, cId);
            if (id.Length > 0 && !seenIds.Add(id))
            {
                issues.Add(new("REVIEW", "Schedule", recNo.ToString(), "Record ID", id,
                    "Duplicate schedule record ID", "Check whether the schedule export contains duplicate rows."));
            }

            var actorKey = owner.Length == 0 ? "blank|" : $"actor|{owner.ToLowerInvariant()}";
            var rawDue = At(row, cDue);
            var rawStatus = At(row, cStat);
            var validDate = CrmTextAndDateRules.TryParseDateTime(rawDue, out var dueStamp);
            var state = UpcomingItinerariesClassifier.ClassifyStatusGroup(rawStatus);
            var kind = cType >= 0 ? ClassifyPlanKind(At(row, cType)) : defaultKind;

            var assessment = !validDate ? "Invalid scheduled date"
                : state == "CLOSED" ? "Closed / cancelled - excluded"
                : state == "UNKNOWN" ? "Unmapped status - excluded; review required"
                : DateOnly.FromDateTime(dueStamp) >= planningStart && DateOnly.FromDateTime(dueStamp) <= planningEnd
                    ? "Scheduled in window"
                    : "Outside planning window";

            if (!actorsByKey.TryGetValue(actorKey, out var actor))
            {
                issues.Add(new("REVIEW", "Schedule", recNo.ToString(), "Owner", owner,
                    "Owner is absent from audit Done By population", "Retained in schedule analysis; not added as an audit actor."));
            }

            if (!validDate || state == "UNKNOWN")
            {
                issues.Add(new("REVIEW", "Schedule", recNo.ToString(), "Date / Status", $"{rawDue} | {rawStatus}",
                    assessment, "Excluded from planned counts; affected actor is flagged Check schedule records."));
                if (actor is not null) actor.PlanBadCount++;
            }

            if (assessment == "Scheduled in window")
            {
                qualifiedPlans.Add(new CrmPlannedItemDto(
                    recNo, owner.Length == 0 ? "(Unassigned schedule)" : owner, kind,
                    At(row, cSubj), rawStatus, dueStamp.ToString("dd MMM yyyy HH:mm"), At(row, cRel), assessment));

                if (actor is not null)
                {
                    actor.PlanCount++;
                    actor.PlanDates.Add(DateOnly.FromDateTime(dueStamp));
                    if (!actor.PlanLast.HasValue || dueStamp > actor.PlanLast.Value) actor.PlanLast = dueStamp;
                    if (DateOnly.FromDateTime(dueStamp) >= gapStart) actor.PlanLateCount++;
                    switch (kind)
                    {
                        case "Meeting": actor.PlanMeetings++; break;
                        case "Visit": actor.PlanVisits++; break;
                        case "Call": actor.PlanCalls++; break;
                        case "Task": actor.PlanTasks++; break;
                        default: actor.PlanOther++; break;
                    }
                }
            }
        }

        return (sheet.SourceLabel, excludedRows, qualifiedPlans);
    }

    private static string ClassifyPlanKind(string raw) =>
        raw.Trim().ToLowerInvariant() switch
        {
            "task" or "tasks" => "Task",
            "call" or "calls" => "Call",
            "event" or "events" or "meeting" or "meetings" or "appointment" => "Meeting",
            "visit" or "visits" or "school visit" => "Visit",
            _ => "Other"
        };

    private static int Col(Dictionary<string, int> map, string[] aliases)
    {
        foreach (var a in aliases) if (map.TryGetValue(a, out var idx)) return idx;
        return -1;
    }

    private static string At(IReadOnlyList<string> row, int idx) =>
        idx >= 0 && idx < row.Count ? row[idx].Trim() : string.Empty;
}
