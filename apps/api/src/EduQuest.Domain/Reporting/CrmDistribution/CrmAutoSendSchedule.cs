using EduQuest.Domain.Common;
using EduQuest.Domain.Reporting.Events;

namespace EduQuest.Domain.Reporting.CrmDistribution;

public sealed class CrmAutoSendSchedule : AggregateRoot<Guid>
{
    private CrmAutoSendSchedule()
    {
        ScheduleBusinessId = string.Empty;
        Title = string.Empty;
        PurposeSummary = string.Empty;
        FilterSnapshotJson = "{}";
        FormatListCsv = "xlsx";
        AuthorizedViewerEmailsJson = "[]";
        IanaTimeZone = "Asia/Manila";
    }

    public string ScheduleBusinessId { get; private set; }
    public Guid OwnerApplicationUserId { get; private set; }
    public string Title { get; private set; }
    public string PurposeSummary { get; private set; }
    public CrmReportKind ReportKind { get; private set; }
    public CrmScheduleSourceKind SourceKind { get; private set; }
    public string? StagedFileName { get; private set; }
    public byte[]? StagedFileBytes { get; private set; }
    public string? StagedScheduleFileName { get; private set; }
    public byte[]? StagedScheduleFileBytes { get; private set; }
    public string? GoogleSheetId { get; private set; }
    public string? GoogleSheetTabName { get; private set; }
    public string FilterSnapshotJson { get; private set; }
    public string FormatListCsv { get; private set; }
    public CrmDeliveryVisibilityMode VisibilityMode { get; private set; }
    public string? TargetSpaceName { get; private set; }
    public string AuthorizedViewerEmailsJson { get; private set; }
    public bool SelfScopePerRecipientDm { get; private set; }
    public string? CoverMessageTemplate { get; private set; }
    public CrmScheduleCadence Cadence { get; private set; }
    public int DaysOfWeekMask { get; private set; }
    public TimeOnly LocalSendTime { get; private set; }
    public string IanaTimeZone { get; private set; }
    public DateOnly EffectiveFromDate { get; private set; }
    public DateOnly? EffectiveUntilDate { get; private set; }
    public int RollingWindowDays { get; private set; }
    public int RetentionDays { get; private set; }
    public DateTimeOffset? NextRunAtUtc { get; private set; }
    public DateTimeOffset? LastRunAtUtc { get; private set; }
    public string? LastRunStatus { get; private set; }
    public CrmScheduleStatus Status { get; private set; }

    public static string FormatBusinessId(long sequenceValue) => $"CRMSCH-{sequenceValue:D5}";

    public static CrmAutoSendSchedule Create(
        string businessId,
        Guid ownerApplicationUserId,
        string title,
        string purposeSummary,
        CrmReportKind reportKind,
        CrmScheduleSourceKind sourceKind,
        string? stagedFileName,
        byte[]? stagedFileBytes,
        string? stagedScheduleFileName,
        byte[]? stagedScheduleFileBytes,
        string? googleSheetId,
        string? googleSheetTabName,
        string filterSnapshotJson,
        string formatListCsv,
        CrmDeliveryVisibilityMode visibilityMode,
        string? targetSpaceName,
        string authorizedViewerEmailsJson,
        bool selfScopePerRecipientDm,
        string? coverMessageTemplate,
        CrmScheduleCadence cadence,
        int daysOfWeekMask,
        TimeOnly localSendTime,
        string ianaTimeZone,
        DateOnly effectiveFromDate,
        DateOnly? effectiveUntilDate,
        int rollingWindowDays,
        int retentionDays,
        DateTimeOffset? nextRunAtUtc)
    {
        if (ownerApplicationUserId == Guid.Empty)
            throw new DomainException("CRM_SCHEDULE_OWNER_REQUIRED", "Schedule owner is required.");
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("CRM_SCHEDULE_TITLE_REQUIRED", "Schedule title is required.");

        return new CrmAutoSendSchedule
        {
            Id = Guid.CreateVersion7(),
            ScheduleBusinessId = businessId.Trim(),
            OwnerApplicationUserId = ownerApplicationUserId,
            Title = title.Trim(),
            PurposeSummary = (purposeSummary ?? string.Empty).Trim(),
            ReportKind = reportKind,
            SourceKind = sourceKind,
            StagedFileName = stagedFileName?.Trim(),
            StagedFileBytes = stagedFileBytes,
            StagedScheduleFileName = stagedScheduleFileName?.Trim(),
            StagedScheduleFileBytes = stagedScheduleFileBytes,
            GoogleSheetId = googleSheetId?.Trim(),
            GoogleSheetTabName = googleSheetTabName?.Trim(),
            FilterSnapshotJson = string.IsNullOrWhiteSpace(filterSnapshotJson) ? "{}" : filterSnapshotJson,
            FormatListCsv = string.IsNullOrWhiteSpace(formatListCsv) ? "xlsx" : formatListCsv.Trim().ToLowerInvariant(),
            VisibilityMode = visibilityMode,
            TargetSpaceName = targetSpaceName?.Trim(),
            AuthorizedViewerEmailsJson = string.IsNullOrWhiteSpace(authorizedViewerEmailsJson) ? "[]" : authorizedViewerEmailsJson,
            SelfScopePerRecipientDm = selfScopePerRecipientDm,
            CoverMessageTemplate = coverMessageTemplate?.Trim(),
            Cadence = cadence,
            DaysOfWeekMask = daysOfWeekMask,
            LocalSendTime = localSendTime,
            IanaTimeZone = string.IsNullOrWhiteSpace(ianaTimeZone) ? "Asia/Manila" : ianaTimeZone.Trim(),
            EffectiveFromDate = effectiveFromDate,
            EffectiveUntilDate = effectiveUntilDate,
            RollingWindowDays = Math.Clamp(rollingWindowDays, 1, 366),
            RetentionDays = Math.Clamp(retentionDays, 1, 90),
            NextRunAtUtc = nextRunAtUtc,
            Status = nextRunAtUtc.HasValue ? CrmScheduleStatus.Active : CrmScheduleStatus.Completed
        };
    }

    public void UpdateConfiguration(
        string title,
        string purposeSummary,
        string filterSnapshotJson,
        string formatListCsv,
        CrmDeliveryVisibilityMode visibilityMode,
        string? targetSpaceName,
        string authorizedViewerEmailsJson,
        bool selfScopePerRecipientDm,
        string? coverMessageTemplate,
        CrmScheduleCadence cadence,
        int daysOfWeekMask,
        TimeOnly localSendTime,
        string ianaTimeZone,
        DateOnly effectiveFromDate,
        DateOnly? effectiveUntilDate,
        int rollingWindowDays,
        int retentionDays,
        DateTimeOffset? nextRunAtUtc,
        string? stagedFileName = null,
        byte[]? stagedFileBytes = null,
        string? googleSheetId = null,
        string? googleSheetTabName = null)
    {
        Title = title.Trim();
        PurposeSummary = (purposeSummary ?? string.Empty).Trim();
        FilterSnapshotJson = string.IsNullOrWhiteSpace(filterSnapshotJson) ? "{}" : filterSnapshotJson;
        FormatListCsv = string.IsNullOrWhiteSpace(formatListCsv) ? "xlsx" : formatListCsv.Trim().ToLowerInvariant();
        VisibilityMode = visibilityMode;
        TargetSpaceName = targetSpaceName?.Trim();
        AuthorizedViewerEmailsJson = string.IsNullOrWhiteSpace(authorizedViewerEmailsJson) ? "[]" : authorizedViewerEmailsJson;
        SelfScopePerRecipientDm = selfScopePerRecipientDm;
        CoverMessageTemplate = coverMessageTemplate?.Trim();
        Cadence = cadence;
        DaysOfWeekMask = daysOfWeekMask;
        LocalSendTime = localSendTime;
        IanaTimeZone = string.IsNullOrWhiteSpace(ianaTimeZone) ? "Asia/Manila" : ianaTimeZone.Trim();
        EffectiveFromDate = effectiveFromDate;
        EffectiveUntilDate = effectiveUntilDate;
        RollingWindowDays = Math.Clamp(rollingWindowDays, 1, 366);
        RetentionDays = Math.Clamp(retentionDays, 1, 90);
        NextRunAtUtc = nextRunAtUtc;
        if (!string.IsNullOrWhiteSpace(stagedFileName) && stagedFileBytes is { Length: > 0 })
        {
            StagedFileName = stagedFileName.Trim();
            StagedFileBytes = stagedFileBytes;
        }
        if (!string.IsNullOrWhiteSpace(googleSheetId))
        {
            GoogleSheetId = googleSheetId.Trim();
            GoogleSheetTabName = googleSheetTabName?.Trim();
        }
        if (Status == CrmScheduleStatus.RequiresOAuthReconnect && nextRunAtUtc.HasValue)
            Status = CrmScheduleStatus.Active;
    }

    public void Pause() => Status = CrmScheduleStatus.Paused;

    public void Resume(DateTimeOffset? nextRunAtUtc)
    {
        NextRunAtUtc = nextRunAtUtc;
        Status = nextRunAtUtc.HasValue ? CrmScheduleStatus.Active : CrmScheduleStatus.Completed;
    }

    public void MarkDueDispatched(DateTimeOffset scheduledForUtc, DateTimeOffset? nextRunAtUtc, DateTimeOffset utcNow)
    {
        LastRunAtUtc = utcNow;
        LastRunStatus = "Queued";
        NextRunAtUtc = nextRunAtUtc;
        if (!nextRunAtUtc.HasValue) Status = CrmScheduleStatus.Completed;
        RaiseDomainEvent(new CrmScheduleDueDomainEvent(Guid.CreateVersion7(), Id, OwnerApplicationUserId, scheduledForUtc, utcNow));
    }

    public void TriggerManualRun(DateTimeOffset utcNow)
    {
        LastRunAtUtc = utcNow;
        LastRunStatus = "Queued (Manual)";
        RaiseDomainEvent(new CrmScheduleDueDomainEvent(Guid.CreateVersion7(), Id, OwnerApplicationUserId, utcNow, utcNow));
    }

    public void RecordExecutionOutcome(string statusSummary, bool requiresOAuthReconnect)
    {
        LastRunStatus = statusSummary.Length > 240 ? statusSummary[..240] : statusSummary;
        if (requiresOAuthReconnect) Status = CrmScheduleStatus.RequiresOAuthReconnect;
    }
}
