using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Identity.ExternalAuth.Commands;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Identity;

public static class GoogleAuthEndpoints
{
    public sealed record GoogleTokenRequest(string IdToken);
    public sealed record RebindGoogleRequest(string NewGoogleSubject, string VerifiedEmail, string AuditReason);

    public static RouteGroupBuilder MapGoogleAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/auth/google")
            .WithTags("Identity.GoogleAuth")
            .RequireRateLimiting(RateLimitingExtensions.AuthStrictPolicy);

        group.MapPost("/bind-first-login", async (
            [FromBody] GoogleTokenRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            HttpContext httpContext,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new BindFirstLoginGoogleIdentityCommand(
                    IdToken: body.IdToken,
                    IdempotencyKey: idempotencyKey ?? string.Empty,
                    UserAgent: httpContext.Request.Headers.UserAgent.FirstOrDefault()),
                ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("BindFirstLoginGoogleIdentity")
        .Produces<GoogleLoginSessionDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPost("/complete-login", async (
            [FromBody] GoogleTokenRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            HttpContext httpContext,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new CompleteGoogleLoginCommand(
                    IdToken: body.IdToken,
                    IdempotencyKey: idempotencyKey ?? string.Empty,
                    UserAgent: httpContext.Request.Headers.UserAgent.FirstOrDefault()),
                ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("CompleteGoogleLogin")
        .Produces<GoogleLoginSessionDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound);

        // Privileged administrative rebind (NOT under /api/v1/auth/google so SessionRevocationValidationMiddleware enforces active admin session)
        endpoints.MapPost("/api/v1/identity/users/{targetUserId:guid}/rebind-google", async (
            Guid targetUserId,
            [FromBody] RebindGoogleRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new RebindGoogleIdentityCommand(
                    TargetUserId: targetUserId,
                    NewGoogleSubject: body.NewGoogleSubject,
                    VerifiedEmail: body.VerifiedEmail,
                    AuditReason: body.AuditReason,
                    IdempotencyKey: idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithTags("Identity.GoogleAuth")
        .WithName("RebindGoogleIdentity")
        .Produces<RebindGoogleIdentityResultDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status409Conflict);

        return group;
    }
}
