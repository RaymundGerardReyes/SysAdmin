using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Identity.AccessControl.Commands;
using EduQuest.Application.Features.Identity.AccessControl.Queries;
using EduQuest.Domain.Identity.AccessControl;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Identity;

public static partial class UserAndAccessControlEndpoints
{
    public sealed record CreateResourcePolicyRequest(
        Guid ApplicationUserId,
        string OperationCode,
        string ResourceType,
        string ResourceIdPattern,
        PolicyEffect Effect,
        string AuditReason);

    private static void MapResourcePolicyEndpoints(RouteGroupBuilder group)
    {
        group.MapGet("/resource-policies", async (
            [FromQuery] Guid? userId,
            [FromQuery] string? resourceType,
            [FromQuery] string? cursor,
            [FromQuery] int? pageSize,
            IQueryDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(
                new ListResourcePoliciesQuery(userId, resourceType, cursor, pageSize ?? 25),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ListResourcePolicies")
        .Produces<CursorPage<ResourcePolicyDto>>(StatusCodes.Status200OK);

        group.MapPost("/resource-policies", async (
            [FromBody] CreateResourcePolicyRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new CreateResourcePolicyCommand(
                    body.ApplicationUserId,
                    body.OperationCode,
                    body.ResourceType,
                    body.ResourceIdPattern,
                    body.Effect,
                    body.AuditReason,
                    idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(
                actorContext.CorrelationId,
                dto => Results.Created($"/api/v1/identity/resource-policies?userId={body.ApplicationUserId}", dto));
        })
        .WithName("CreateResourcePolicy")
        .Produces<ResourcePolicyDto>(StatusCodes.Status201Created);

        group.MapDelete("/resource-policies/{policyId:guid}", async (
            Guid policyId,
            [FromQuery] string auditReason,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new DeleteResourcePolicyCommand(policyId, auditReason, idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId, _ => Results.NoContent());
        })
        .WithName("DeleteResourcePolicy")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
