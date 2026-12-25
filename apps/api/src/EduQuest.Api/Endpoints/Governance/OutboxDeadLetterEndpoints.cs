using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Governance.Outbox.Commands;
using EduQuest.Application.Features.Governance.Outbox.Queries;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Governance;

public static class OutboxDeadLetterEndpoints
{
    public sealed record ReplayOutboxRequest(string AuditReason);

    public static RouteGroupBuilder MapOutboxDeadLetterEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/governance/outbox")
            .WithTags("Governance.Outbox");

        group.MapGet("/dead-letters", async (
            int? limit,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new ListDeadLetterOutboxQuery(limit ?? 25), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ListDeadLetterOutbox")
        .Produces<IReadOnlyList<DeadLetterOutboxItemDto>>(StatusCodes.Status200OK);

        group.MapPost("/dead-letters/{outboxMessageId:guid}/replay", async (
            Guid outboxMessageId,
            [FromBody] ReplayOutboxRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new ReplayDeadLetterOutboxCommand(
                    outboxMessageId,
                    body.AuditReason,
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ReplayDeadLetterOutbox")
        .Produces<OutboxReplayedDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status412PreconditionFailed);

        return group;
    }
}
