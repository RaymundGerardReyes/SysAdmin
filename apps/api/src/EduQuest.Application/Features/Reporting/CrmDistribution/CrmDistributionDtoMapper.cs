using System.Text.Json;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Domain.Reporting.CrmDistribution;

namespace EduQuest.Application.Features.Reporting.CrmDistribution;

internal static class CrmDistributionDtoMapper
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static CrmReportDeliveryDto ToDeliveryDto(CrmReportDelivery d)
    {
        var included = DeserializeList(d.IncludedActorsJson);
        var formats = ExtractAvailableFormats(d);
        var grants = d.ViewerGrants
            .OrderBy(g => g.NormalizedEmail, StringComparer.OrdinalIgnoreCase)
            .Select(g => new CrmViewerGrantDto(
                g.Id, g.NormalizedEmail, g.DmSpaceName, g.DeliveryStatus,
                g.FirstViewedAtUtc, g.LastDownloadedAtUtc, g.DownloadCount))
            .ToArray();

        return new CrmReportDeliveryDto(
            d.Id, d.DeliveryBusinessId, d.ScheduleId, d.SenderDisplayName, d.SenderEmail,
            d.ReportKind.ToString(), d.Title, d.PurposeSummary, d.WindowLabel, included,
            d.VisibilityMode.ToString(), d.TargetSpaceName, d.GoogleChatMessageName,
            d.DeliveryStatus.ToString(), d.FailureDetail, d.PrimaryFileName, formats,
            d.ExpiresAtUtc, d.CreatedAtUtc, grants);
    }

    public static CrmAutoSendScheduleDto ToScheduleDto(
        CrmAutoSendSchedule s,
        DateTimeOffset utcNow,
        bool ownerChatConnected,
        string ownerChatStatus)
    {
        var formats = s.FormatListCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var emails = DeserializeList(s.AuthorizedViewerEmailsJson);
        var upcoming = s.Status == CrmScheduleStatus.Active
            ? CrmScheduleTimeCalculator.PreviewUpcomingRunsUtc(
                s.Cadence, s.DaysOfWeekMask, s.LocalSendTime, s.IanaTimeZone,
                s.EffectiveFromDate, s.EffectiveUntilDate, utcNow, 3)
            : [];

        return new CrmAutoSendScheduleDto(
            s.Id, s.ScheduleBusinessId, s.Title, s.PurposeSummary,
            s.ReportKind.ToString(), s.SourceKind.ToString(),
            s.StagedFileName, s.GoogleSheetId, s.GoogleSheetTabName,
            formats, s.VisibilityMode.ToString(), s.TargetSpaceName, emails,
            s.SelfScopePerRecipientDm, s.Cadence.ToString(), s.DaysOfWeekMask,
            s.LocalSendTime.ToString("HH:mm"), s.IanaTimeZone,
            s.EffectiveFromDate, s.EffectiveUntilDate, s.RollingWindowDays, s.RetentionDays,
            s.NextRunAtUtc, upcoming, s.LastRunAtUtc, s.LastRunStatus,
            s.Status.ToString(), ownerChatConnected, ownerChatStatus, s.CreatedAtUtc);
    }

    public static IReadOnlyList<string> ExtractAvailableFormats(CrmReportDelivery d)
    {
        var set = new List<string>();
        var primaryExt = Path.GetExtension(d.PrimaryFileName).TrimStart('.').ToLowerInvariant();
        if (!string.IsNullOrWhiteSpace(primaryExt)) set.Add(primaryExt);

        if (!string.IsNullOrWhiteSpace(d.AdditionalArtifactsJson))
        {
            try
            {
                var extras = JsonSerializer.Deserialize<List<CrmStoredArtifactEntry>>(d.AdditionalArtifactsJson, JsonOptions);
                if (extras is not null)
                {
                    foreach (var ex in extras)
                    {
                        var fmt = ex.Format.Trim().ToLowerInvariant();
                        if (!string.IsNullOrWhiteSpace(fmt) && !set.Contains(fmt, StringComparer.OrdinalIgnoreCase))
                            set.Add(fmt);
                    }
                }
            }
            catch
            {
                // Ignore malformed optional artifacts JSON
            }
        }
        return set;
    }

    public static IReadOnlyList<string> DeserializeList(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        try
        {
            return JsonSerializer.Deserialize<List<string>>(json, JsonOptions) ?? [];
        }
        catch
        {
            return [];
        }
    }
}
