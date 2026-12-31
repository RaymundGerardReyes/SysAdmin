using EduQuest.Domain.Common;

namespace EduQuest.Application.Abstractions.Reporting;

public sealed record CrmActivityAnalysisInput(
    string AuditFileName,
    byte[] AuditFileContent,
    DateOnly ActivityStart,
    int ActivityDays,
    DateOnly PlanningStart,
    DateOnly PlanningEnd,
    int LowThreshold = 2,
    string? ScheduleFileName = null,
    byte[]? ScheduleFileContent = null,
    bool PlanCompleteConfirmed = false,
    IReadOnlyList<string>? ExcludedDoneBy = null,
    string? SelectedPerson = null,
    IReadOnlyList<string>? IncludedDoneBy = null,
    IReadOnlyDictionary<string, string>? ActorPurposes = null,
    bool UseZohoBiginLive = false);

public sealed record CrmActorSummaryDto(
    string PersonName,
    int AllSourceEvents,
    int PeriodEvents,
    int ActivityChanges,
    int DistinctTalkKpi,
    int MeetingEvents,
    int CallEvents,
    int TaskEvents,
    int NoteEvents,
    int EmailEvents,
    int PipelineEvents,
    int OtherEvents,
    int AddedCount,
    int UpdatedCount,
    int DeletedCount,
    int RepeatExtras,
    int AdminExportEvents,
    int ActiveDatesCount,
    int DistinctRecordsCount,
    int DistinctAccountsCount,
    string? LatestEditLabel,
    string ActivityReviewStatus,
    string TalkKpiStatus,
    string PlanningReviewStatus,
    int PlannedCount,
    int PlannedMeetings,
    int PlannedVisits,
    int PlannedCalls,
    int PlannedTasks,
    int PlannedOther,
    int PlannedDatesCount,
    int PlannedLateWindowCount,
    string? LatestPlanLabel);

public sealed record CrmTaggedAuditEventDto(
    int SourceRow,
    string DoneBy,
    string AuditedTimeLabel,
    string Action,
    string ActionGroup,
    string Module,
    string ActivityGroup,
    string RecordName,
    string RelatedModule,
    string RelatedName,
    string AccountName,
    string Pipeline,
    bool IsCoreActivity,
    bool IsRepeatExtra,
    string TalkKpiStatus);

public sealed record CrmPlannedItemDto(
    int SourceRow,
    string Owner,
    string ActivityKind,
    string Subject,
    string Status,
    string ScheduledAtLabel,
    string RelatedTo,
    string Assessment);

public sealed record CrmDataCheckIssueDto(
    string Level,
    string Source,
    string RecordNumber,
    string Field,
    string ObservedValue,
    string WhatNeedsReview,
    string SuggestedNextStep);

public sealed record CrmActivityReportDto(
    string AuditSourceLabel,
    string? ScheduleSourceLabel,
    bool PlanProvided,
    bool PlanCompleteConfirmed,
    DateOnly ActivityStart,
    DateOnly ActivityEnd,
    int ActivityDays,
    DateOnly PlanningStart,
    DateOnly PlanningEnd,
    DateOnly GapStart,
    int LowThreshold,
    string TargetStageLabel,
    int OriginalAuditRows,
    int ExcludedAuditRows,
    int AnalyzedAuditRows,
    int UnattributedAuditRows,
    int ExcludedPlanRows,
    int PeopleAnalyzedCount,
    int PeriodLoggedActionsCount,
    int PeriodActivityChangesCount,
    int TotalDistinctTalkKpiCount,
    int PeopleToReviewCount,
    IReadOnlyList<CrmActorSummaryDto> Actors,
    IReadOnlyList<CrmTaggedAuditEventDto> PeriodEvents,
    IReadOnlyList<CrmPlannedItemDto> QualifiedPlans,
    IReadOnlyList<CrmDataCheckIssueDto> DataChecks,
    DateTimeOffset GeneratedAtUtc,
    IReadOnlyList<CrmDiscoveredActorDto>? DiscoveredActors = null)
{
    public IReadOnlyList<CrmDiscoveredActorDto> DiscoveredActors { get; init; } = DiscoveredActors ?? [];
}

public interface ICrmActivityService
{
    Result<CrmActivityReportDto> Analyze(CrmActivityAnalysisInput input);
    Task<Result<CrmActivityReportDto>> AnalyzeAsync(CrmActivityAnalysisInput input, CancellationToken ct);
    Result<ReportFileDto> Export(CrmActivityAnalysisInput input, CrmBinaryExportFormat format);
    Task<Result<ReportFileDto>> ExportAsync(CrmActivityAnalysisInput input, CrmBinaryExportFormat format, CancellationToken ct);
}
