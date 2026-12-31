using System.Globalization;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Domain.Common;

namespace EduQuest.Infrastructure.Reporting.CrmIntelligence;

/// <summary>
/// Port of EDUQUEST | UPCOMING ITINERARIES (EQUI_* v2.6).
/// Groups open/active CRM tasks A-Z by Task Owner, ordered earliest-to-latest Due Date,
/// omits Task Id from all visible output, and applies owner exclusions prior to metrics/checks.
/// </summary>
internal static class UpcomingItinerariesEngine
{
    public static Result<UpcomingItinerariesReportDto> Analyze(
        UpcomingItinerariesInput input,
        IReadOnlyCollection<string> configuredExclusions,
        DateTimeOffset utcNow,
        int maxRows = 200_000)
    {
        var sheetResult = CrmTabularFileReader.Read(input.FileName, input.FileContent, maxRows);
        if (sheetResult.IsFailure) return sheetResult.Error;
        return AnalyzeSheet(sheetResult.Value, input, configuredExclusions, utcNow);
    }

    public static Result<UpcomingItinerariesReportDto> AnalyzeSheet(
        CrmTabularSheet sheet,
        UpcomingItinerariesInput input,
        IReadOnlyCollection<string> configuredExclusions,
        DateTimeOffset utcNow)
    {
        if (!UpcomingItinerariesClassifier.TryDiscoverHeader(sheet.Rows, out var headerIndex, out var cols))
        {
            return Error.Validation(
                "ITINERARY_HEADERS_MISSING",
                "Required Task export fields were not found: Task Owner, Subject, Due Date, and Status.");
        }

        var excludedOwners = CrmTextAndDateRules.BuildExcludedSet(configuredExclusions, input.ExcludedOwners);
        var includedAllowlist = CrmActorFilterHelper.BuildIncludedSet(input.IncludedOwners);
        var discoveredCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var seenTaskIds = new HashSet<string>(StringComparer.Ordinal);
        var checks = new List<UpcomingItinerarySourceCheckDto>();
        var ownerBuckets = new Dictionary<string, (string DisplayOwner, List<UpcomingItineraryItemDto> Items)>(StringComparer.OrdinalIgnoreCase);
        var allPlannedDates = new HashSet<DateOnly>();

        int totalRows = 0, includedRows = 0, outsideRows = 0, closedRows = 0;
        int unknownStatusRows = 0, invalidDateRows = 0, blankOwnerRows = 0, duplicateIdRows = 0, excludedOwnerRows = 0;

        for (var i = headerIndex + 1; i < sheet.Rows.Count; i++)
        {
            var row = sheet.Rows[i];
            if (!UpcomingItinerariesClassifier.RowHasContent(row)) continue;

            totalRows++;
            var sourceRowNumber = i + 1;
            var taskId = UpcomingItinerariesClassifier.Field(row, cols.TaskId);
            var owner = CrmTextAndDateRules.NormalizePersonName(UpcomingItinerariesClassifier.Field(row, cols.Owner));
            var subject = UpcomingItinerariesClassifier.Field(row, cols.Subject);
            var description = UpcomingItinerariesClassifier.Field(row, cols.Description);
            var rawDue = UpcomingItinerariesClassifier.Field(row, cols.DueDate);
            var rawStatus = UpcomingItinerariesClassifier.Field(row, cols.Status);

            if (owner.Length > 0)
            {
                discoveredCounts[owner] = discoveredCounts.GetValueOrDefault(owner) + 1;
            }

            // Centralized owner exclusion / inclusion filter happens BEFORE duplicate check, metrics, or grouping.
            if (CrmActorFilterHelper.IsExcluded(owner, excludedOwners, includedAllowlist))
            {
                excludedOwnerRows++;
                continue;
            }

            if (taskId.Length > 0 && !seenTaskIds.Add(taskId))
            {
                duplicateIdRows++;
                checks.Add(UpcomingItinerariesClassifier.BuildCheck(sourceRowNumber, owner, "Duplicate source record",
                    "A source record identifier already appeared earlier in the export."));
            }

            if (owner.Length == 0)
            {
                blankOwnerRows++;
                checks.Add(UpcomingItinerariesClassifier.BuildCheck(sourceRowNumber, owner, "Blank Task Owner",
                    "This task cannot be assigned to an employee itinerary until an owner is present."));
            }

            if (!CrmTextAndDateRules.TryParseDateOnly(rawDue, out var dueDate))
            {
                invalidDateRows++;
                checks.Add(UpcomingItinerariesClassifier.BuildCheck(sourceRowNumber, owner, "Invalid Due Date", rawDue));
                continue;
            }

            var statusGroup = UpcomingItinerariesClassifier.ClassifyStatusGroup(rawStatus);
            if (statusGroup == "CLOSED")
            {
                closedRows++;
            }
            else if (statusGroup == "UNKNOWN")
            {
                unknownStatusRows++;
                checks.Add(UpcomingItinerariesClassifier.BuildCheck(sourceRowNumber, owner, "Unrecognized Status", rawStatus));
            }
            else if (dueDate < input.StartDate || dueDate > input.EndDate)
            {
                outsideRows++;
            }
            else if (owner.Length > 0)
            {
                var itineraryType = UpcomingItinerariesClassifier.ClassifyItineraryType(subject, description);
                var notes = UpcomingItinerariesClassifier.BuildNotes(
                    description,
                    UpcomingItinerariesClassifier.Field(row, cols.Reminder),
                    UpcomingItinerariesClassifier.Field(row, cols.Repeat),
                    UpcomingItinerariesClassifier.Field(row, cols.Tag));
                var item = new UpcomingItineraryItemDto(
                    DueDate: dueDate,
                    DueDateLabel: dueDate.ToString("ddd, dd MMM", CultureInfo.InvariantCulture),
                    ItineraryType: itineraryType,
                    Subject: subject,
                    RelatedTo: UpcomingItinerariesClassifier.Field(row, cols.RelatedTo),
                    ContactName: UpcomingItinerariesClassifier.Field(row, cols.Contact),
                    Priority: UpcomingItinerariesClassifier.Field(row, cols.Priority),
                    Status: rawStatus,
                    Notes: notes);

                if (!ownerBuckets.TryGetValue(owner, out var bucket))
                {
                    bucket = (owner, []);
                    ownerBuckets[owner] = bucket;
                }
                bucket.Items.Add(item);
                allPlannedDates.Add(dueDate);
                includedRows++;
            }
        }

        if (totalRows == 0)
        {
            return Error.Validation("ITINERARY_NO_DATA_ROWS", "The Task export contains no data rows beneath the header.");
        }

        var sections = ownerBuckets.Values
            .OrderBy(b => b.DisplayOwner, StringComparer.OrdinalIgnoreCase)
            .Select(b =>
            {
                var sorted = b.Items
                    .OrderBy(x => x.DueDate)
                    .ThenBy(x => x.ItineraryType, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(x => x.Subject, StringComparer.OrdinalIgnoreCase)
                    .ToArray();
                var first = sorted[0].DueDate;
                var last = sorted[^1].DueDate;
                var distinctDates = sorted.Select(x => x.DueDate).Distinct().Count();
                return new UpcomingItineraryOwnerSectionDto(
                    TaskOwner: b.DisplayOwner,
                    PlanCount: sorted.Length,
                    DistinctDateCount: distinctDates,
                    FirstDate: first,
                    LastDate: last,
                    DateSpanLabel: $"{first.ToString("dd MMM", CultureInfo.InvariantCulture)} - {last.ToString("dd MMM", CultureInfo.InvariantCulture)}",
                    Items: sorted);
            })
            .ToArray();

        var summary = new UpcomingItinerariesSourceSummaryDto(
            totalRows, includedRows, outsideRows, closedRows,
            unknownStatusRows, invalidDateRows, blankOwnerRows, excludedOwnerRows, duplicateIdRows);

        var windowLabel = $"{input.StartDate.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)} - {input.EndDate.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)}";

        var discoveredActors = CrmActorFilterHelper.BuildDiscoveredRoster(
            discoveredCounts, excludedOwners, includedAllowlist, input.ActorPurposes, "Weekly Itinerary Briefing");

        return new UpcomingItinerariesReportDto(
            SourceLabel: sheet.SourceLabel,
            StartDate: input.StartDate,
            EndDate: input.EndDate,
            WindowLabel: windowLabel,
            UpcomingPlansCount: includedRows,
            TaskOwnerCount: sections.Length,
            PlannedDateCount: allPlannedDates.Count,
            ReviewItemCount: checks.Count,
            SourceSummary: summary,
            OwnerSections: sections,
            SourceChecks: checks,
            GeneratedAtUtc: utcNow,
            DiscoveredActors: discoveredActors);
    }
}
