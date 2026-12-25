using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Reporting.Exports;
using EduQuest.Application.Features.Reporting.Search.Queries.ExecuteAuthorizedRankedSearch;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Reporting;

public static class RankedSearchEndpoints
{
    public sealed record ExportSummarySheetRequest(
        string ReportKey,
        string? TargetSpreadsheetId,
        bool DryRun);

    public static RouteGroupBuilder MapReportingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/reporting")
            .WithTags("Reporting");

        group.MapGet("/search", async (
            string q,
            string? category,
            int? limit,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(
                new ExecuteAuthorizedRankedSearchQuery(q, category, limit ?? 20), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ExecuteAuthorizedRankedSearch")
        .Produces<RankedSearchResultDto>(StatusCodes.Status200OK);

        group.MapGet("/overview", async (
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new GetWorkspaceOverviewQuery(), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("GetWorkspaceOverview")
        .Produces<OverviewDashboardDto>(StatusCodes.Status200OK);

        group.MapPost("/exports/sheet", async (
            [FromBody] ExportSummarySheetRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new ExportReportingSummarySheetCommand(
                    body.ReportKey,
                    body.TargetSpreadsheetId,
                    body.DryRun,
                    idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ExportReportingSummarySheet")
        .Produces<ReportingExportDispatchDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        return group;
    }
}
