using EduQuest.Application.Abstractions.Reporting;

namespace EduQuest.Api.Endpoints.Reporting;

public sealed record ForwardCrmReportToChatRequest(
    string ReportKind,
    string Title,
    string PurposeSummary,
    string? PrimaryFileName,
    string? PrimaryFileBase64,
    string? ScheduleFileName,
    string? ScheduleFileBase64,
    CrmDistributionFilterSnapshot Filter,
    IReadOnlyList<string> Formats,
    string VisibilityMode,
    string? TargetSpaceName,
    IReadOnlyList<string> AuthorizedViewerEmails,
    bool SelfScopePerRecipientDm = false,
    string? CoverMessage = null,
    int RetentionDays = 30,
    bool UseZohoBiginLive = false);

public sealed record CreateCrmAutoSendScheduleRequest(
    string Title,
    string PurposeSummary,
    string ReportKind,
    string SourceKind,
    string? StagedFileName,
    string? StagedFileBase64,
    string? StagedScheduleFileName,
    string? StagedScheduleFileBase64,
    string? GoogleSheetId,
    string? GoogleSheetTabName,
    CrmDistributionFilterSnapshot Filter,
    IReadOnlyList<string> Formats,
    string VisibilityMode,
    string? TargetSpaceName,
    IReadOnlyList<string> AuthorizedViewerEmails,
    bool SelfScopePerRecipientDm,
    string? CoverMessageTemplate,
    string Cadence,
    int DaysOfWeekMask,
    string LocalSendTime,
    string IanaTimeZone,
    DateOnly EffectiveFromDate,
    DateOnly? EffectiveUntilDate = null,
    int RollingWindowDays = 7,
    int RetentionDays = 30);

public sealed record InspectSpaceViewerAlignmentRequest(
    IReadOnlyList<string> AllowlistedEmails);

public sealed record ToggleScheduleStatusRequest(bool Pause);
