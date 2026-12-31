using System.Globalization;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Domain.Common;

namespace EduQuest.Infrastructure.Reporting.CrmIntelligence;

/// <summary>
/// Port of EDUQUEST | ACTIVITY INTELLIGENCE WORKSPACE (EQAL_* v7.14).
/// Evaluates Done By audit evidence, 15-minute burst-deduplicated Call/Talk/Visit KPIs,
/// repeat fingerprints, optional schedule readiness, and transparent data-quality notices.
/// </summary>
internal static class CrmActivityEngine
{
    private static readonly string[] RequiredAuditHeaders =
    [
        "done by", "action", "module", "record name", "related module",
        "related name", "account name", "audited time", "pipeline"
    ];

    public static Result<CrmActivityReportDto> Analyze(
        CrmActivityAnalysisInput input,
        IReadOnlyCollection<string> configuredExclusions,
        DateTimeOffset utcNow,
        int maxRows = 200_000)
    {
        var auditSheetRes = CrmTabularFileReader.Read(input.AuditFileName, input.AuditFileContent, maxRows);
        if (auditSheetRes.IsFailure) return auditSheetRes.Error;

        CrmTabularSheet? scheduleSheet = null;
        if (input.ScheduleFileContent is { Length: > 0 })
        {
            var schedRead = CrmTabularFileReader.Read(input.ScheduleFileName ?? "schedule.csv", input.ScheduleFileContent, maxRows);
            if (schedRead.IsFailure) return schedRead.Error;
            scheduleSheet = schedRead.Value;
        }

        return AnalyzeSheets(auditSheetRes.Value, scheduleSheet, input, configuredExclusions, utcNow);
    }

    public static Result<CrmActivityReportDto> AnalyzeSheets(
        CrmTabularSheet auditSheet,
        CrmTabularSheet? scheduleSheet,
        CrmActivityAnalysisInput input,
        IReadOnlyCollection<string> configuredExclusions,
        DateTimeOffset utcNow)
    {
        if (!TryMatchAuditHeaders(auditSheet.Rows, out var headerIdx, out var colIndexes))
        {
            return Error.Validation(
                "AUDIT_HEADERS_MISSING",
                "Required audit headers not found in rows 1-25: Done By, Action, Module, Record Name, Related Module, Related Name, Account Name, Audited Time, Pipeline.");
        }

        var activityEnd = input.ActivityStart.AddDays(input.ActivityDays - 1);
        var planSpanDays = input.PlanningEnd.DayNumber - input.PlanningStart.DayNumber + 1;
        var gapStart = input.PlanningStart.AddDays(planSpanDays / 2);
        var excludedActors = CrmTextAndDateRules.BuildExcludedSet(configuredExclusions, input.ExcludedDoneBy);
        var includedAllowlist = CrmActorFilterHelper.BuildIncludedSet(input.IncludedDoneBy);
        var discoveredCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        var issues = new List<CrmDataCheckIssueDto>();
        var rawIncluded = new List<(int SourceRow, string[] Fields, DateTime? Stamp, bool InPeriod)>();
        var kpiCandidates = new List<RawAuditCandidateRow>();

        int originalAuditRows = 0, excludedAuditRows = 0;

        for (var r = headerIdx + 1; r < auditSheet.Rows.Count; r++)
        {
            var row = auditSheet.Rows[r];
            if (!row.Any(v => !string.IsNullOrWhiteSpace(v))) continue;

            originalAuditRows++;
            var fields = new string[9];
            for (var j = 0; j < 9; j++)
            {
                fields[j] = colIndexes[j] < row.Count ? row[colIndexes[j]].Trim() : string.Empty;
            }

            var normDoneBy = CrmTextAndDateRules.NormalizePersonName(fields[0]);
            if (normDoneBy.Length > 0)
            {
                discoveredCounts[normDoneBy] = discoveredCounts.GetValueOrDefault(normDoneBy) + 1;
            }

            if (CrmActorFilterHelper.IsExcluded(normDoneBy, excludedActors, includedAllowlist))
            {
                excludedAuditRows++;
                continue;
            }

            var sourceRowNo = r + 1;
            DateTime? parsedStamp = null;
            var inPeriod = false;
            if (CrmTextAndDateRules.TryParseDateTime(fields[7], out var dt))
            {
                parsedStamp = dt;
                var dOnly = DateOnly.FromDateTime(dt);
                inPeriod = dOnly >= input.ActivityStart && dOnly <= activityEnd;
                if (inPeriod)
                {
                    kpiCandidates.Add(new RawAuditCandidateRow(
                        sourceRowNo, normDoneBy, fields[1], fields[2], fields[3], fields[4], fields[5], dt));
                }
            }
            else
            {
                issues.Add(new CrmDataCheckIssueDto(
                    "REVIEW", "Audit", sourceRowNo.ToString(CultureInfo.InvariantCulture), "Audited Time", fields[7],
                    "Missing or invalid timestamp", "Retained in source totals; excluded from dated period counts."));
            }

            rawIncluded.Add((sourceRowNo, fields, parsedStamp, inPeriod));
        }

        if (originalAuditRows == 0)
            return Error.Validation("AUDIT_NO_DATA_ROWS", "The audit export contains no data rows beneath its header.");

        if (rawIncluded.Count == 0)
            return Error.Validation("AUDIT_ALL_EXCLUDED", "No reportable audit records remain after applying Done By exclusions.");

        var talkStatusByRow = TalkKpiBurstClassifier.BuildStatusMap(kpiCandidates);
        var actorsByKey = new Dictionary<string, MutableActorStats>(StringComparer.OrdinalIgnoreCase);
        var seenFingerprints = new HashSet<string>(StringComparer.Ordinal);
        var periodEvents = new List<(DateTime Stamp, CrmTaggedAuditEventDto Dto)>();

        foreach (var (sourceRowNo, f, stamp, inPeriod) in rawIncluded)
        {
            var normName = CrmTextAndDateRules.NormalizePersonName(f[0]);
            var isBlank = normName.Length == 0;
            var actorKey = isBlank ? "blank|" : $"actor|{normName.ToLowerInvariant()}";
            if (!actorsByKey.TryGetValue(actorKey, out var actor))
            {
                actor = new MutableActorStats(isBlank ? "(Blank Done By)" : normName, isBlank);
                actorsByKey[actorKey] = actor;
            }

            CrmActivityActorBuilder.TallyAuditEvent(
                actor, f, stamp, inPeriod, seenFingerprints, talkStatusByRow, sourceRowNo, periodEvents);
        }

        if (actorsByKey.ContainsKey("blank|"))
        {
            issues.Add(new("REVIEW", "Audit", "", "Done By", "",
                "Some audit records have no actor", "Unattributed records are counted in source totals but have no person worksheet."));
        }

        string? scheduleLabel = null;
        var planProvided = scheduleSheet is not null;
        var excludedPlanRows = 0;
        var qualifiedPlans = new List<CrmPlannedItemDto>();

        if (planProvided)
        {
            var schedRes = CrmActivityScheduleLoader.LoadOptionalScheduleSheet(
                scheduleSheet!,
                input.PlanningStart, input.PlanningEnd, gapStart,
                excludedActors, actorsByKey, issues);
            if (schedRes.IsFailure) return schedRes.Error;
            (scheduleLabel, excludedPlanRows, qualifiedPlans) = schedRes.Value;
        }

        var namedActors = actorsByKey.Values
            .Where(a => !a.IsBlankActor)
            .OrderBy(a => a.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (namedActors.Length == 0)
            return Error.Validation("AUDIT_NO_NAMED_ACTORS", "There are no named people in the Done By column.");

        var actorDtos = namedActors
            .Select(a => CrmActivityActorBuilder.ToSummaryDto(a, input.LowThreshold, planProvided, input.PlanCompleteConfirmed))
            .ToArray();

        var unattributed = actorsByKey.TryGetValue("blank|", out var blankActor) ? blankActor.AllSourceEvents : 0;
        var sortedEvents = periodEvents.OrderByDescending(e => e.Stamp).Select(e => e.Dto).ToArray();

        var discoveredActors = CrmActorFilterHelper.BuildDiscoveredRoster(
            discoveredCounts, excludedActors, includedAllowlist, input.ActorPurposes, "Talk KPI Review");

        return new CrmActivityReportDto(
            AuditSourceLabel: auditSheet.SourceLabel,
            ScheduleSourceLabel: scheduleLabel,
            PlanProvided: planProvided,
            PlanCompleteConfirmed: input.PlanCompleteConfirmed,
            ActivityStart: input.ActivityStart,
            ActivityEnd: activityEnd,
            ActivityDays: input.ActivityDays,
            PlanningStart: input.PlanningStart,
            PlanningEnd: input.PlanningEnd,
            GapStart: gapStart,
            LowThreshold: input.LowThreshold,
            TargetStageLabel: CrmTextAndDateRules.BuildTargetStageLabel(input.ActivityStart, activityEnd),
            OriginalAuditRows: originalAuditRows,
            ExcludedAuditRows: excludedAuditRows,
            AnalyzedAuditRows: rawIncluded.Count,
            UnattributedAuditRows: unattributed,
            ExcludedPlanRows: excludedPlanRows,
            PeopleAnalyzedCount: namedActors.Length,
            PeriodLoggedActionsCount: actorsByKey.Values.Sum(a => a.PeriodEvents),
            PeriodActivityChangesCount: actorsByKey.Values.Sum(a => a.CoreChanges),
            TotalDistinctTalkKpiCount: namedActors.Sum(a => a.DistinctTalkKpi),
            PeopleToReviewCount: namedActors.Count(a => a.CoreChanges <= input.LowThreshold || a.BadDateCount > 0),
            Actors: actorDtos,
            PeriodEvents: sortedEvents,
            QualifiedPlans: qualifiedPlans,
            DataChecks: issues,
            GeneratedAtUtc: utcNow,
            DiscoveredActors: discoveredActors);
    }

    private static bool TryMatchAuditHeaders(IReadOnlyList<IReadOnlyList<string>> rows, out int headerIdx, out int[] cols)
    {
        var limit = Math.Min(rows.Count, 25);
        for (var r = 0; r < limit; r++)
        {
            var hit = Enumerable.Repeat(-1, 9).ToArray();
            var matched = 0;
            for (var c = 0; c < Math.Min(rows[r].Count, 45); c++)
            {
                var label = CrmTextAndDateRules.CanonicalHeader(rows[r][c]);
                for (var j = 0; j < 9; j++)
                {
                    if (label == RequiredAuditHeaders[j] && hit[j] < 0)
                    {
                        hit[j] = c;
                        matched++;
                        break;
                    }
                }
            }
            if (matched == 9)
            {
                headerIdx = r;
                cols = hit;
                return true;
            }
        }
        headerIdx = -1;
        cols = [];
        return false;
    }
}
