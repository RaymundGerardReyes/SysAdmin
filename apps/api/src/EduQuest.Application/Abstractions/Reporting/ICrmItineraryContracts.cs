using EduQuest.Domain.Common;

namespace EduQuest.Application.Abstractions.Reporting;

public enum CrmBinaryExportFormat
{
    Xlsx = 1,
    Pdf = 2,
    Csv = 3
}

public sealed record CrmDiscoveredActorDto(
    string CrmName,
    bool IsIncluded,
    string PurposeTag,
    Guid? MatchedEmployeeId,
    string? EmployeeBusinessId,
    string? MatchedWorkEmail,
    string? DepartmentName,
    bool HasGoogleChatIdentity,
    int MetricCount);

public sealed record UpcomingItinerariesInput(
    string FileName,
    byte[] FileContent,
    DateOnly StartDate,
    DateOnly EndDate,
    IReadOnlyList<string>? ExcludedOwners = null,
    IReadOnlyList<string>? IncludedOwners = null,
    IReadOnlyDictionary<string, string>? ActorPurposes = null,
    bool UseZohoBiginLive = false);

/// <summary>
/// Single visible itinerary plan row. Source Task Id is intentionally omitted per contract.
/// </summary>
public sealed record UpcomingItineraryItemDto(
    DateOnly DueDate,
    string DueDateLabel,
    string ItineraryType,
    string Subject,
    string RelatedTo,
    string ContactName,
    string Priority,
    string Status,
    string Notes);

public sealed record UpcomingItineraryOwnerSectionDto(
    string TaskOwner,
    int PlanCount,
    int DistinctDateCount,
    DateOnly FirstDate,
    DateOnly LastDate,
    string DateSpanLabel,
    IReadOnlyList<UpcomingItineraryItemDto> Items);

public sealed record UpcomingItinerarySourceCheckDto(
    string Level,
    int SourceRow,
    string TaskOwner,
    string CheckName,
    string SourceValueOrNote,
    string RecommendedAction);

public sealed record UpcomingItinerariesSourceSummaryDto(
    int TotalSourceRows,
    int IncludedRows,
    int OutsideWindowRows,
    int ClosedRows,
    int UnknownStatusRows,
    int InvalidDateRows,
    int BlankOwnerRows,
    int ExcludedOwnerRows,
    int DuplicateIdRows);

public sealed record UpcomingItinerariesReportDto(
    string SourceLabel,
    DateOnly StartDate,
    DateOnly EndDate,
    string WindowLabel,
    int UpcomingPlansCount,
    int TaskOwnerCount,
    int PlannedDateCount,
    int ReviewItemCount,
    UpcomingItinerariesSourceSummaryDto SourceSummary,
    IReadOnlyList<UpcomingItineraryOwnerSectionDto> OwnerSections,
    IReadOnlyList<UpcomingItinerarySourceCheckDto> SourceChecks,
    DateTimeOffset GeneratedAtUtc,
    IReadOnlyList<CrmDiscoveredActorDto>? DiscoveredActors = null)
{
    public IReadOnlyList<CrmDiscoveredActorDto> DiscoveredActors { get; init; } = DiscoveredActors ?? [];
}

public interface ICrmItineraryService
{
    Result<UpcomingItinerariesReportDto> Analyze(UpcomingItinerariesInput input);
    Task<Result<UpcomingItinerariesReportDto>> AnalyzeAsync(UpcomingItinerariesInput input, CancellationToken ct);
    Result<ReportFileDto> Export(UpcomingItinerariesInput input, CrmBinaryExportFormat format);
    Task<Result<ReportFileDto>> ExportAsync(UpcomingItinerariesInput input, CrmBinaryExportFormat format, CancellationToken ct);
}
