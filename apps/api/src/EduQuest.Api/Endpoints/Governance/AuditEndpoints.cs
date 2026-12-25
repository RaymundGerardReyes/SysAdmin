using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Governance.Audit.Queries;
using EduQuest.Domain.Governance.Audit;

namespace EduQuest.Api.Endpoints.Governance;

public static class AuditEndpoints
{
    public static RouteGroupBuilder MapAuditEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/governance/audit")
            .WithTags("Governance.Audit");

        group.MapGet("/events", async (
            string? commandName,
            string? actorId,
            string? targetEntityType,
            string? targetEntityId,
            AuditResultStatus? resultStatus,
            DateTimeOffset? fromUtc,
            DateTimeOffset? toUtc,
            string? cursor,
            int? limit,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(
                new SearchAuditEventsQuery(
                    commandName,
                    actorId,
                    targetEntityType,
                    targetEntityId,
                    resultStatus,
                    fromUtc,
                    toUtc,
                    cursor,
                    limit ?? 25),
                ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("SearchAuditEvents")
        .Produces<CursorPage<AuditEventSummaryDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/events/{auditEventId:guid}", async (
            Guid auditEventId,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new GetAuditEventByIdQuery(auditEventId), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("GetAuditEventById")
        .Produces<AuditEventDetailDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound);

        return group;
    }
}
