using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Identity.Sessions.Commands;
using EduQuest.Application.Features.Identity.Sessions.Queries;
using EduQuest.Application.Features.Identity.Users.Commands;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Identity;

public static class SessionEndpoints
{
    public sealed record ReasonRequest(string AuditReason);

    public static RouteGroupBuilder MapSessionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/identity")
            .WithTags("Identity.Sessions");

        group.MapGet("/sessions/current", async (
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new GetCurrentSessionQuery(), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("GetCurrentSession")
        .Produces<CurrentSessionDetails>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/sessions/current/sign-out", async (
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new SignOutCurrentSessionCommand(idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("SignOutCurrentSession")
        .Produces<SignOutSessionDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/users/{targetUserId:guid}/sessions/revoke", async (
            Guid targetUserId,
            [FromBody] ReasonRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new RevokeUserSessionsCommand(
                    TargetUserId: targetUserId,
                    AuditReason: body.AuditReason,
                    IdempotencyKey: idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("RevokeUserSessions")
        .Produces<SessionRevocationResultDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/users/{targetUserId:guid}/emergency-disable", async (
            Guid targetUserId,
            [FromBody] ReasonRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new EmergencyDisableUserCommand(
                    TargetUserId: targetUserId,
                    AuditReason: body.AuditReason,
                    IdempotencyKey: idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("EmergencyDisableUser")
        .Produces<EmergencyDisableResultDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);

        return group;
    }
}
