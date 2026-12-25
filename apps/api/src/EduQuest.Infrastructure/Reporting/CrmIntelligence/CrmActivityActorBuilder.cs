using System.Globalization;
using System.Text;
using EduQuest.Application.Abstractions.Reporting;

namespace EduQuest.Infrastructure.Reporting.CrmIntelligence;

/// <summary>
/// Accumulates per-actor CRM audit metrics and builds immutable actor summary DTOs.
/// </summary>
internal static class CrmActivityActorBuilder
{
    public static void TallyAuditEvent(
        MutableActorStats actor,
        string[] fields,
        DateTime? stamp,
        bool inPeriod,
        HashSet<string> seenFingerprints,
        IReadOnlyDictionary<int, string> talkStatusByRow,
        int sourceRowNo,
        List<(DateTime Stamp, CrmTaggedAuditEventDto Dto)> periodEvents)
    {
        actor.AllSourceEvents++;
        if (!stamp.HasValue) actor.BadDateCount++;

        var actGroup = TalkKpiBurstClassifier.ClassifyActivityGroup(fields[2]);
        var actionGroup = TalkKpiBurstClassifier.ClassifyActionGroup(fields[1], fields[2]);
        var isCore = TalkKpiBurstClassifier.IsCoreActivity(actGroup, actionGroup);

        if (!inPeriod || !stamp.HasValue) return;

        actor.PeriodEvents++;
        actor.ActiveDates.Add(DateOnly.FromDateTime(stamp.Value));
        actor.DistinctRecords.Add($"{actGroup}|{fields[3]}|{fields[5]}|{fields[6]}");
        if (!string.IsNullOrWhiteSpace(fields[6])) actor.DistinctAccounts.Add(fields[6]);

        switch (actGroup)
        {
            case "Task": actor.TaskEvents++; break;
            case "Call": actor.CallEvents++; break;
            case "Meeting": actor.MeetingEvents++; break;
            case "Note": actor.NoteEvents++; break;
            case "Email": actor.EmailEvents++; break;
            case "Pipeline": actor.PipelineEvents++; break;
            default: actor.OtherEvents++; break;
        }

        if (actionGroup == "Added") actor.AddedCount++;
        else if (actionGroup == "Updated") actor.UpdatedCount++;
        else if (actionGroup == "Deleted") actor.DeletedCount++;
        else if (actionGroup == "Admin / export") actor.AdminExportEvents++;

        var isRepeat = !seenFingerprints.Add(BuildFingerprint(fields));
        if (isRepeat) actor.RepeatExtras++;

        if (isCore)
        {
            actor.CoreChanges++;
            if (!actor.LastCoreEdit.HasValue || stamp.Value > actor.LastCoreEdit.Value)
                actor.LastCoreEdit = stamp.Value;
        }

        var talkStatus = "-";
        if (TalkKpiBurstClassifier.IsPotentialSource(fields[2], fields[3]))
        {
            talkStatus = talkStatusByRow.GetValueOrDefault(sourceRowNo, "REVIEW - Call/Talk KPI source row was not classified");
            if (TalkKpiBurstClassifier.IsCountedStatus(talkStatus)) actor.DistinctTalkKpi++;
        }

        periodEvents.Add((stamp.Value, new CrmTaggedAuditEventDto(
            sourceRowNo, actor.DisplayName,
            stamp.Value.ToString("dd MMM yyyy HH:mm", CultureInfo.InvariantCulture),
            fields[1], actionGroup, fields[2], actGroup, fields[3], fields[4], fields[5], fields[6], fields[8],
            isCore, isRepeat, talkStatus)));
    }

    public static CrmActorSummaryDto ToSummaryDto(
        MutableActorStats a,
        int lowThreshold,
        bool planProvided,
        bool planCompleteConfirmed) =>
        new(
            PersonName: a.DisplayName,
            AllSourceEvents: a.AllSourceEvents,
            PeriodEvents: a.PeriodEvents,
            ActivityChanges: a.CoreChanges,
            DistinctTalkKpi: a.DistinctTalkKpi,
            MeetingEvents: a.MeetingEvents,
            CallEvents: a.CallEvents,
            TaskEvents: a.TaskEvents,
            NoteEvents: a.NoteEvents,
            EmailEvents: a.EmailEvents,
            PipelineEvents: a.PipelineEvents,
            OtherEvents: a.OtherEvents,
            AddedCount: a.AddedCount,
            UpdatedCount: a.UpdatedCount,
            DeletedCount: a.DeletedCount,
            RepeatExtras: a.RepeatExtras,
            AdminExportEvents: a.AdminExportEvents,
            ActiveDatesCount: a.ActiveDates.Count,
            DistinctRecordsCount: a.DistinctRecords.Count,
            DistinctAccountsCount: a.DistinctAccounts.Count,
            LatestEditLabel: a.LastCoreEdit?.ToString("dd MMM yyyy HH:mm", CultureInfo.InvariantCulture),
            ActivityReviewStatus: BuildFriendlyAuditStatus(a, lowThreshold),
            TalkKpiStatus: a.DistinctTalkKpi > 0 ? "Distinct Talk KPI interactions recorded" : "No distinct Talk KPI interactions found",
            PlanningReviewStatus: BuildFriendlyPlanStatus(a, planProvided, planCompleteConfirmed),
            PlannedCount: a.PlanCount,
            PlannedMeetings: a.PlanMeetings,
            PlannedVisits: a.PlanVisits,
            PlannedCalls: a.PlanCalls,
            PlannedTasks: a.PlanTasks,
            PlannedOther: a.PlanOther,
            PlannedDatesCount: a.PlanDates.Count,
            PlannedLateWindowCount: a.PlanLateCount,
            LatestPlanLabel: a.PlanLast?.ToString("dd MMM yyyy HH:mm", CultureInfo.InvariantCulture));

    private static string BuildFriendlyAuditStatus(MutableActorStats a, int lowThreshold) =>
        a.BadDateCount > 0 ? "Check timestamp data"
        : a.CoreChanges == 0 ? "No activity edits in export"
        : a.CoreChanges <= lowThreshold ? "Few activity edits in export"
        : "Activity edits recorded";

    private static string BuildFriendlyPlanStatus(MutableActorStats a, bool planProvided, bool confirmed) =>
        !planProvided ? "No schedule source supplied"
        : a.PlanBadCount > 0 ? "Check schedule records"
        : !confirmed ? "Schedule coverage unconfirmed"
        : a.PlanCount == 0 ? "No planned entries in source"
        : a.PlanLateCount == 0 ? "No later-period planned entries"
        : "Planned entries recorded";

    private static string BuildFingerprint(string[] fields)
    {
        var sb = new StringBuilder(128);
        foreach (var v in fields) sb.Append(v.Length).Append(':').Append(v).Append(';');
        return sb.ToString();
    }
}
