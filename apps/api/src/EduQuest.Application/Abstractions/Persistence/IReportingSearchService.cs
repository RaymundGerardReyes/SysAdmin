namespace EduQuest.Application.Abstractions.Persistence;

public sealed record RankedSearchHitDto(
    string DomainCategory,
    string EntityType,
    string EntityId,
    string BusinessId,
    string Title,
    string Subtitle,
    string RoutePath,
    int MatchTier,
    double RankScore);

public sealed record RankedSearchResultDto(
    string QueryText,
    int ReturnedCount,
    IReadOnlyList<RankedSearchHitDto> Hits);

public sealed record OverviewDashboardDto(
    int ActiveDepartmentCount,
    int ActiveEmployeeCount,
    int ActiveServiceCount,
    int UpcomingDueSubscriptionCount,
    int OverdueSubscriptionCount,
    int UnverifiedSubscriptionCount,
    int OffboardedEmployeesWithPendingAccessCount,
    int UnverifiedServiceAccountCount,
    int UnreadNotificationCount,
    string LoginRegistrySyncStatus,
    DateTimeOffset? LastLoginRegistrySyncAtUtc,
    IReadOnlyList<SubscriptionDueSummaryDto> UrgentSubscriptions);

public interface IReportingSearchService
{
    Task<RankedSearchResultDto> ExecuteAuthorizedSearchAsync(
        string queryText,
        string? domainCategory,
        int limit,
        CancellationToken ct);

    Task<OverviewDashboardDto> GetWorkspaceOverviewAsync(CancellationToken ct);
}
