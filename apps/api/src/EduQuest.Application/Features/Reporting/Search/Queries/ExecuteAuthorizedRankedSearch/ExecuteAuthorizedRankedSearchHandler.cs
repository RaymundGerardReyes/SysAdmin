using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Reporting.Search.Queries.ExecuteAuthorizedRankedSearch;

public sealed class ExecuteAuthorizedRankedSearchHandler(IReportingSearchService searchService)
    : IQueryHandler<ExecuteAuthorizedRankedSearchQuery, RankedSearchResultDto>
{
    public async Task<Result<RankedSearchResultDto>> HandleAsync(
        ExecuteAuthorizedRankedSearchQuery query,
        CancellationToken ct) =>
        Result<RankedSearchResultDto>.Success(
            await searchService.ExecuteAuthorizedSearchAsync(
                query.QueryText,
                query.DomainCategory,
                query.Limit,
                ct));
}

public sealed record GetWorkspaceOverviewQuery : IQuery<OverviewDashboardDto>
{
    public string QueryName => "Reporting.GetWorkspaceOverview";
    public string? TargetEntityType => "OverviewDashboard";
}

public sealed class GetWorkspaceOverviewHandler(IReportingSearchService searchService)
    : IQueryHandler<GetWorkspaceOverviewQuery, OverviewDashboardDto>
{
    public async Task<Result<OverviewDashboardDto>> HandleAsync(
        GetWorkspaceOverviewQuery query,
        CancellationToken ct) =>
        Result<OverviewDashboardDto>.Success(
            await searchService.GetWorkspaceOverviewAsync(ct));
}
