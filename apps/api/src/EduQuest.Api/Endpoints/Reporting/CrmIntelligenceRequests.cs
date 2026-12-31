namespace EduQuest.Api.Endpoints.Reporting;

public sealed record AnalyzeUpcomingItinerariesRequest(
    string? FileName,
    string? FileBase64,
    DateOnly StartDate,
    DateOnly EndDate,
    IReadOnlyList<string>? ExcludedOwners = null,
    IReadOnlyList<string>? IncludedOwners = null,
    IReadOnlyDictionary<string, string>? ActorPurposes = null,
    bool UseZohoBiginLive = false);

public sealed record ExportUpcomingItinerariesRequest(
    string? FileName,
    string? FileBase64,
    DateOnly StartDate,
    DateOnly EndDate,
    string Format,
    IReadOnlyList<string>? ExcludedOwners = null,
    IReadOnlyList<string>? IncludedOwners = null,
    IReadOnlyDictionary<string, string>? ActorPurposes = null,
    bool UseZohoBiginLive = false);

public sealed record AnalyzeCrmActivityLogsRequest(
    string? AuditFileName,
    string? AuditFileBase64,
    DateOnly ActivityStart,
    int ActivityDays,
    DateOnly PlanningStart,
    DateOnly PlanningEnd,
    int LowThreshold = 2,
    string? ScheduleFileName = null,
    string? ScheduleFileBase64 = null,
    bool PlanCompleteConfirmed = false,
    IReadOnlyList<string>? ExcludedDoneBy = null,
    IReadOnlyList<string>? IncludedDoneBy = null,
    IReadOnlyDictionary<string, string>? ActorPurposes = null,
    bool UseZohoBiginLive = false);

public sealed record ExportCrmActivityLogsRequest(
    string? AuditFileName,
    string? AuditFileBase64,
    DateOnly ActivityStart,
    int ActivityDays,
    DateOnly PlanningStart,
    DateOnly PlanningEnd,
    string Format,
    int LowThreshold = 2,
    string? ScheduleFileName = null,
    string? ScheduleFileBase64 = null,
    bool PlanCompleteConfirmed = false,
    IReadOnlyList<string>? ExcludedDoneBy = null,
    string? SelectedPerson = null,
    IReadOnlyList<string>? IncludedDoneBy = null,
    IReadOnlyDictionary<string, string>? ActorPurposes = null,
    bool UseZohoBiginLive = false);
