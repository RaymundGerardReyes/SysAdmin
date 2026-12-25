using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Access.Credentials.Commands;
using EduQuest.Application.Features.Access.Credentials.Queries;
using EduQuest.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Access;

public static class CredentialReleaseEndpoints
{
    public sealed record IssueCredentialReleaseRequest(
        int? ExpiresInMinutes = null,
        string? SecretVersionReference = null);

    public sealed record RevokeCredentialReleaseRequest(string AuditReason);

    public sealed record CredentialReleaseRedeemedResponse(
        Guid ReleaseId,
        Guid AccessAssignmentId,
        Guid ServiceId,
        string ServiceName,
        Guid ServiceAccountId,
        string AccountIdentifier,
        string ServiceAccountDisplayLabel,
        string AccessRole,
        string RecipientEmployeeFullName,
        string SecretValue,
        DateTimeOffset ConsumedAtUtc);

    public static RouteGroupBuilder MapCredentialReleaseEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var assignmentGroup = endpoints.MapGroup("/api/v1/access/assignments/{assignmentId:guid}/credential-releases")
            .WithTags("Access.CredentialReleases");

        assignmentGroup.MapGet("/", async (
            Guid assignmentId,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new ListAssignmentCredentialReleasesQuery(assignmentId), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ListAssignmentCredentialReleases")
        .Produces<IReadOnlyList<CredentialReleaseStatusDto>>(StatusCodes.Status200OK);

        assignmentGroup.MapPost("/", async (
            Guid assignmentId,
            [FromBody] IssueCredentialReleaseRequest? body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new IssueCredentialReleaseCommand(
                    assignmentId,
                    body?.ExpiresInMinutes,
                    body?.SecretVersionReference,
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(
                actorContext.CorrelationId,
                created => Results.Created($"/api/v1/access/credential-releases/{created.ReleaseId}", created));
        })
        .WithName("IssueCredentialRelease")
        .Produces<CredentialReleaseIssuedDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status409Conflict);

        var releaseGroup = endpoints.MapGroup("/api/v1/access/credential-releases")
            .WithTags("Access.CredentialReleases");

        releaseGroup.MapGet("/{releaseId:guid}", async (
            Guid releaseId,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new GetCredentialReleaseStatusQuery(releaseId), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("GetCredentialReleaseStatus")
        .Produces<CredentialReleaseStatusDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);

        releaseGroup.MapPost("/{releaseId:guid}/redeem", async (
            Guid releaseId,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICredentialRedemptionSecretBuffer secretBuffer,
            ICurrentActorContext actorContext,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            httpContext.Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
            httpContext.Response.Headers.Pragma = "no-cache";

            var result = await dispatcher.SendAsync(
                new RedeemCredentialReleaseCommand(releaseId, idempotencyKey ?? string.Empty),
                ct);

            if (!result.IsSuccess)
            {
                return result.Error.ToProblemResult(actorContext.CorrelationId);
            }

            // Fail closed on any idempotency replay: one-time secret is only present in memory on the single atomic claim.
            var secret = secretBuffer.Take(result.Value.ReleaseId);
            if (string.IsNullOrEmpty(secret))
            {
                return Error.Conflict(
                    "CREDENTIAL_RELEASE_ALREADY_CONSUMED",
                    "This one-time credential release has already been redeemed and cannot be replayed.")
                    .ToProblemResult(actorContext.CorrelationId);
            }

            var claimed = result.Value;
            return Results.Ok(new CredentialReleaseRedeemedResponse(
                claimed.ReleaseId,
                claimed.AccessAssignmentId,
                claimed.ServiceId,
                claimed.ServiceName,
                claimed.ServiceAccountId,
                claimed.AccountIdentifier,
                claimed.ServiceAccountDisplayLabel,
                claimed.AccessRole,
                claimed.RecipientEmployeeFullName,
                secret,
                claimed.ConsumedAtUtc));
        })
        .WithName("RedeemCredentialRelease")
        .RequireRateLimiting(RateLimitingExtensions.CredentialRedeemPolicy)
        .Produces<CredentialReleaseRedeemedResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status409Conflict);

        releaseGroup.MapPost("/{releaseId:guid}/revoke", async (
            Guid releaseId,
            [FromBody] RevokeCredentialReleaseRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new RevokeCredentialReleaseCommand(releaseId, body.AuditReason, idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("RevokeCredentialRelease")
        .Produces<CredentialReleaseRevokedDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status409Conflict);

        return releaseGroup;
    }
}
