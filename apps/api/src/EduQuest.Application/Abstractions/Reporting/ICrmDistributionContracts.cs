using EduQuest.Domain.Common;
using EduQuest.Domain.Reporting.CrmDistribution;

namespace EduQuest.Application.Abstractions.Reporting;

public sealed record CrmDistributionFilterSnapshot(
    DateOnly? StartDate,
    DateOnly? EndDate,
    DateOnly? ActivityStart,
    int? ActivityDays,
    DateOnly? PlanningStart,
    DateOnly? PlanningEnd,
    int LowThreshold,
    bool PlanCompleteConfirmed,
    IReadOnlyList<string> IncludedActors,
    IReadOnlyList<string> ExcludedActors,
    IReadOnlyDictionary<string, string> ActorPurposes);

public sealed record CrmViewerGrantDto(
    Guid GrantId,
    string NormalizedEmail,
    string? DmSpaceName,
    string DeliveryStatus,
    DateTimeOffset? FirstViewedAtUtc,
    DateTimeOffset? LastDownloadedAtUtc,
    int DownloadCount);

public sealed record CrmReportDeliveryDto(
    Guid Id,
    string DeliveryBusinessId,
    Guid? ScheduleId,
    string SenderDisplayName,
    string SenderEmail,
    string ReportKind,
    string Title,
    string PurposeSummary,
    string WindowLabel,
    IReadOnlyList<string> IncludedActors,
    string VisibilityMode,
    string? TargetSpaceName,
    string? GoogleChatMessageName,
    string DeliveryStatus,
    string? FailureDetail,
    string PrimaryFileName,
    IReadOnlyList<string> AvailableFormats,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset CreatedAtUtc,
    IReadOnlyList<CrmViewerGrantDto> ViewerGrants);

public sealed record CrmAutoSendScheduleDto(
    Guid Id,
    string ScheduleBusinessId,
    string Title,
    string PurposeSummary,
    string ReportKind,
    string SourceKind,
    string? StagedFileName,
    string? GoogleSheetId,
    string? GoogleSheetTabName,
    IReadOnlyList<string> Formats,
    string VisibilityMode,
    string? TargetSpaceName,
    IReadOnlyList<string> AuthorizedViewerEmails,
    bool SelfScopePerRecipientDm,
    string Cadence,
    int DaysOfWeekMask,
    string LocalSendTime,
    string IanaTimeZone,
    DateOnly EffectiveFromDate,
    DateOnly? EffectiveUntilDate,
    int RollingWindowDays,
    int RetentionDays,
    DateTimeOffset? NextRunAtUtc,
    IReadOnlyList<DateTimeOffset> UpcomingRunsUtc,
    DateTimeOffset? LastRunAtUtc,
    string? LastRunStatus,
    string Status,
    bool OwnerChatConnected,
    string OwnerChatStatus,
    DateTimeOffset CreatedAtUtc);

public sealed record CrmSharedReportDetailDto(
    Guid DeliveryId,
    string DeliveryBusinessId,
    string Title,
    string PurposeSummary,
    string WindowLabel,
    string SenderDisplayName,
    string SenderEmail,
    string ReportKind,
    IReadOnlyList<string> IncludedActors,
    string ReportSummaryJson,
    string PrimaryFileName,
    IReadOnlyList<string> AvailableFormats,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset CreatedAtUtc,
    bool IsExpired,
    IReadOnlyList<CrmViewerGrantDto> ViewerGrants);

public sealed record CrmSpaceViewerAlignmentDto(
    string SpaceId,
    int TotalHumanMembers,
    IReadOnlyList<string> MatchedMembers,
    IReadOnlyList<string> UnlistedMembers);

public sealed record CrmStoredArtifactEntry(
    string Format,
    string FileName,
    string ContentType,
    string ContentBase64);

public interface ICrmDistributionRepository
{
    Task<string> NextScheduleBusinessIdAsync(CancellationToken ct);
    Task<string> NextDeliveryBusinessIdAsync(CancellationToken ct);
    Task AddScheduleAsync(CrmAutoSendSchedule schedule, CancellationToken ct);
    Task<CrmAutoSendSchedule?> GetScheduleByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<CrmAutoSendSchedule>> ListSchedulesAsync(int limit, CancellationToken ct);
    Task<IReadOnlyList<CrmAutoSendSchedule>> ClaimDueSchedulesAsync(DateTimeOffset utcNow, int batchSize, CancellationToken ct);
    Task AddDeliveryAsync(CrmReportDelivery delivery, CancellationToken ct);
    Task<CrmReportDelivery?> GetDeliveryByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<CrmReportDelivery>> ListDeliveriesAsync(int limit, CancellationToken ct);
    Task<(Guid UserId, string DisplayName, string NormalizedEmail, bool IsSuperAdmin)?> ResolveCurrentUserAsync(string actorId, Guid? sessionId, CancellationToken ct);
    Task<IReadOnlyDictionary<Guid, (bool Connected, string Status)>> GetOwnerChatStatusesAsync(IReadOnlyCollection<Guid> userIds, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}

public interface ICrmChatDistributionGateway
{
    Task<Result<CrmSpaceViewerAlignmentDto>> InspectSpaceViewerAlignmentAsync(
        Guid actorUserId,
        string spaceId,
        IReadOnlyCollection<string> allowlistedEmails,
        CancellationToken ct);

    Task DispatchDeliveryToGoogleChatAsync(Guid deliveryId, string correlationId, CancellationToken ct);
    Task ExecuteScheduledAutoSendAsync(Guid scheduleId, DateTimeOffset scheduledForUtc, string correlationId, CancellationToken ct);
}
