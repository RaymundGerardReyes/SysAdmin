using System.Text.Json;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Domain.Common;
using EduQuest.Domain.Reporting.CrmDistribution;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Reporting.CrmIntelligence;

/// <summary>
/// Resolves staged, linked Google Sheet, or live Zoho Bigin API data for a scheduled CRM auto-send,
/// builds artifacts using the schedule's rolling IANA window and inclusion filter, and persists a CrmReportDelivery.
/// </summary>
public sealed class CrmScheduledAutoSendRunner(
    ICrmDistributionRepository repository,
    ICrmItineraryService itineraryService,
    ICrmActivityService activityService,
    IReadOnlySheetGateway sheetGateway,
    EduQuestDbContext dbContext,
    TimeProvider timeProvider,
    IZohoBiginSyncOrchestrator? zohoBiginSync = null)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<Guid?> BuildDeliveryForScheduleAsync(
        Guid scheduleId,
        DateTimeOffset scheduledForUtc,
        CancellationToken ct)
    {
        var schedule = await repository.GetScheduleByIdAsync(scheduleId, ct);
        if (schedule is null) return null;

        var useZohoLive = schedule.SourceKind == CrmScheduleSourceKind.ZohoBiginLiveApi;
        string fileName = "zoho-bigin-live.csv";
        byte[] fileBytes = [];

        if (useZohoLive)
        {
            if (zohoBiginSync is not null)
                await zohoBiginSync.EnsureFreshForScheduledReportAsync(TimeSpan.FromMinutes(15), ct);
        }
        else
        {
            var sourceResult = await ResolveScheduleSourceBytesAsync(schedule, ct);
            if (sourceResult.IsFailure)
            {
                schedule.RecordExecutionOutcome($"Source error: {sourceResult.Error.Message}", false);
                await repository.SaveChangesAsync(ct);
                return null;
            }
            (fileName, fileBytes) = sourceResult.Value;
        }
        var filter = string.IsNullOrWhiteSpace(schedule.FilterSnapshotJson)
            ? new CrmDistributionFilterSnapshot(null, null, null, null, null, null, 2, false, [], [], new Dictionary<string, string>())
            : JsonSerializer.Deserialize<CrmDistributionFilterSnapshot>(schedule.FilterSnapshotJson, JsonOptions)!;

        var tz = CrmScheduleTimeCalculator.ResolveTimeZone(schedule.IanaTimeZone);
        var localToday = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(scheduledForUtc, tz).DateTime);
        var formats = schedule.FormatListCsv
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(f => f switch { "csv" => CrmBinaryExportFormat.Csv, "pdf" => CrmBinaryExportFormat.Pdf, _ => CrmBinaryExportFormat.Xlsx })
            .Distinct()
            .ToArray();
        if (formats.Length == 0) formats = [CrmBinaryExportFormat.Xlsx];

        var owner = await dbContext.ApplicationUsers.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == schedule.OwnerApplicationUserId, ct);
        var senderName = owner?.DisplayName ?? "Scheduled Automation";
        var senderEmail = owner?.NormalizedEmail ?? "automation@eduquest.internal";

        string windowLabel;
        string summaryJson;
        IReadOnlyList<string> includedNames;
        var artifacts = new List<(CrmBinaryExportFormat Format, ReportFileDto File)>();

        if (schedule.ReportKind == CrmReportKind.UpcomingItineraries)
        {
            var start = localToday;
            var end = localToday.AddDays(Math.Max(0, schedule.RollingWindowDays - 1));
            var input = new UpcomingItinerariesInput(fileName, fileBytes, start, end, filter.ExcludedActors, filter.IncludedActors, filter.ActorPurposes, useZohoLive);
            var analysis = await itineraryService.AnalyzeAsync(input, ct);
            if (analysis.IsFailure)
            {
                schedule.RecordExecutionOutcome(analysis.Error.Message, false);
                await repository.SaveChangesAsync(ct);
                return null;
            }
            windowLabel = analysis.Value.WindowLabel;
            includedNames = analysis.Value.OwnerSections.Select(s => s.TaskOwner).ToArray();
            summaryJson = JsonSerializer.Serialize(analysis.Value, JsonOptions);
            foreach (var fmt in formats)
            {
                var exp = await itineraryService.ExportAsync(input, fmt, ct);
                if (exp.IsSuccess) artifacts.Add((fmt, exp.Value));
            }
        }
        else
        {
            var actEnd = localToday.AddDays(-1);
            var actStart = actEnd.AddDays(-(Math.Max(1, schedule.RollingWindowDays) - 1));
            var input = new CrmActivityAnalysisInput(
                fileName, fileBytes, actStart, schedule.RollingWindowDays, localToday, localToday.AddDays(6),
                filter.LowThreshold, schedule.StagedScheduleFileName, schedule.StagedScheduleFileBytes,
                filter.PlanCompleteConfirmed, filter.ExcludedActors, null, filter.IncludedActors, filter.ActorPurposes, useZohoLive);
            var analysis = await activityService.AnalyzeAsync(input, ct);
            if (analysis.IsFailure)
            {
                schedule.RecordExecutionOutcome(analysis.Error.Message, false);
                await repository.SaveChangesAsync(ct);
                return null;
            }
            windowLabel = $"{analysis.Value.ActivityStart:dd MMM yyyy} - {analysis.Value.ActivityEnd:dd MMM yyyy}";
            includedNames = analysis.Value.Actors.Select(a => a.PersonName).ToArray();
            summaryJson = JsonSerializer.Serialize(analysis.Value, JsonOptions);
            foreach (var fmt in formats)
            {
                var exp = await activityService.ExportAsync(input, fmt, ct);
                if (exp.IsSuccess) artifacts.Add((fmt, exp.Value));
            }
        }

        if (artifacts.Count == 0)
        {
            schedule.RecordExecutionOutcome("No exportable artifacts produced.", false);
            await repository.SaveChangesAsync(ct);
            return null;
        }

        var utcNow = timeProvider.GetUtcNow();
        var primary = artifacts[0].File;
        var additional = artifacts.Skip(1).Select(a => new CrmStoredArtifactEntry(
            a.Format.ToString().ToLowerInvariant(), a.File.FileName, a.File.ContentType, Convert.ToBase64String(a.File.Content))).ToArray();
        var viewers = JsonSerializer.Deserialize<List<string>>(schedule.AuthorizedViewerEmailsJson, JsonOptions) ?? [];

        var delivery = CrmReportDelivery.CreatePending(
            businessId: await repository.NextDeliveryBusinessIdAsync(ct),
            scheduleId: schedule.Id,
            ownerApplicationUserId: schedule.OwnerApplicationUserId,
            senderDisplayName: senderName,
            senderEmail: senderEmail,
            reportKind: schedule.ReportKind,
            title: schedule.Title,
            purposeSummary: schedule.PurposeSummary,
            windowLabel: windowLabel,
            includedActorsJson: JsonSerializer.Serialize(includedNames, JsonOptions),
            visibilityMode: schedule.VisibilityMode,
            targetSpaceName: schedule.TargetSpaceName,
            coverMessage: schedule.CoverMessageTemplate,
            selfScopePerRecipientDm: schedule.SelfScopePerRecipientDm,
            reportSummaryJson: summaryJson,
            primaryFileName: primary.FileName,
            primaryContentType: primary.ContentType,
            primaryFileBytes: primary.Content,
            additionalArtifactsJson: additional.Length > 0 ? JsonSerializer.Serialize(additional, JsonOptions) : null,
            authorizedViewerEmails: viewers,
            expiresAtUtc: utcNow.AddDays(schedule.RetentionDays),
            utcNow: utcNow,
            enqueueOutboxDispatch: false);

        await repository.AddDeliveryAsync(delivery, ct);
        await repository.SaveChangesAsync(ct);
        return delivery.Id;
    }

    private async Task<Result<(string FileName, byte[] Bytes)>> ResolveScheduleSourceBytesAsync(
        CrmAutoSendSchedule schedule,
        CancellationToken ct)
    {
        if (schedule.SourceKind == CrmScheduleSourceKind.StagedFile)
        {
            if (schedule.StagedFileBytes is not { Length: > 0 } || string.IsNullOrWhiteSpace(schedule.StagedFileName))
                return Error.Validation("CRM_SCHEDULE_STAGED_FILE_MISSING", "Staged source file is missing on this schedule.");
            return (schedule.StagedFileName, schedule.StagedFileBytes);
        }

        var tabFilter = string.IsNullOrWhiteSpace(schedule.GoogleSheetTabName) ? null : new[] { schedule.GoogleSheetTabName };
        var tabs = await sheetGateway.ReadWorkbookTabsAsync(schedule.GoogleSheetId ?? string.Empty, tabFilter, ct);
        if (tabs.Count == 0)
            return Error.NotFound("CRM_SCHEDULE_SHEET_EMPTY", $"No matching tab found in Google Sheet '{schedule.GoogleSheetId}'.");

        var tab = tabs[0];
        return ($"{tab.TabName}.csv", CrmCsvRenderer.SerializeRawSheetToCsv(tab.Headers, tab.Rows));
    }
}
