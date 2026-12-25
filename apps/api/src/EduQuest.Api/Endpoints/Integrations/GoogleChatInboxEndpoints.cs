using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Integrations.GoogleChat;
using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.GoogleChat;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Integrations;

public static class GoogleChatInboxEndpoints
{
    public sealed record ConnectGoogleChatRequest(string AuthorizationCode);
    public sealed record SendGoogleChatMessageRequest(string Text, string? ThreadName = null);
    public sealed record MarkGoogleChatSpaceReadRequest(DateTimeOffset? ReadTimeUtc = null);

    public static RouteGroupBuilder MapGoogleChatInboxEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/integrations/google-chat")
            .WithTags("Integrations.GoogleChat");

        group.MapGet("/status", async (
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new GetGoogleChatConnectionStatusQuery(), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("GetGoogleChatConnectionStatus")
        .Produces<GoogleChatConnectionStatusDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/connect", async (
            [FromBody] ConnectGoogleChatRequest body,
            [FromHeader(Name = "X-Requested-With")] string? requestedWith,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            IServerAuthorizationService authz,
            IApplicationUserRepository userRepository,
            IGoogleChatOAuthService oauthService,
            IGoogleChatTokenProtector tokenProtector,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            if (!string.Equals(requestedWith, "XmlHttpRequest", StringComparison.OrdinalIgnoreCase))
                return Error.Validation("GCHAT_CSRF_HEADER_REQUIRED", "Missing required X-Requested-With: XmlHttpRequest header.").ToProblemResult(actorContext.CorrelationId);

            if (string.IsNullOrWhiteSpace(body.AuthorizationCode))
                return Error.Validation("GCHAT_AUTH_CODE_REQUIRED", "Google OAuth authorization code is required.").ToProblemResult(actorContext.CorrelationId);

            var decision = await authz.AuthorizeAsync(new AuthorizationRequest("Integrations.ConnectGoogleChatInbox", true, nameof(GoogleChatConnection), null), ct);
            if (!decision.IsAllowed)
                return Error.Forbidden(decision.DenialCode ?? "AUTHZ_DENIED", decision.DenialReason ?? "Access denied.").ToProblemResult(actorContext.CorrelationId);

            var userId = await userRepository.ResolveActorUserIdAsync(actorContext.ActorId, actorContext.SessionId, ct);
            if (!userId.HasValue)
                return Error.Unauthorized("AUTHZ_ACTOR_UNKNOWN", "Authenticated user could not be resolved.").ToProblemResult(actorContext.CorrelationId);

            var exchange = await oauthService.ExchangeAuthorizationCodeAsync(body.AuthorizationCode, ct);
            if (exchange.IsFailure)
                return exchange.Error.ToProblemResult(actorContext.CorrelationId);

            var protectedAccess = await tokenProtector.ProtectAsync(userId.Value, "access", exchange.Value.AccessToken, ct);
            ProtectedTokenBlob? protectedRefresh = !string.IsNullOrWhiteSpace(exchange.Value.RefreshToken)
                ? await tokenProtector.ProtectAsync(userId.Value, "refresh", exchange.Value.RefreshToken, ct)
                : null;

            var result = await dispatcher.SendAsync(new ConnectGoogleChatInboxCommand(
                userId.Value,
                exchange.Value.GoogleSubject,
                exchange.Value.GoogleEmail,
                exchange.Value.GrantedScopes,
                protectedAccess,
                exchange.Value.AccessTokenExpiresAtUtc,
                protectedRefresh,
                string.IsNullOrWhiteSpace(idempotencyKey) ? Guid.CreateVersion7().ToString("N") : idempotencyKey), ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ConnectGoogleChatInbox")
        .Produces<GoogleChatConnectionStatusDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapDelete("/connection", async (
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            IApplicationUserRepository userRepository,
            IGoogleChatConnectionRepository connectionRepository,
            IGoogleChatTokenProtector tokenProtector,
            IGoogleChatOAuthService oauthService,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            string? tokenToRevoke = null;
            var userId = await userRepository.ResolveActorUserIdAsync(actorContext.ActorId, actorContext.SessionId, ct);
            if (userId.HasValue)
            {
                var existing = await connectionRepository.GetByUserIdAsync(userId.Value, ct);
                var blob = existing?.GetRefreshTokenBlob() ?? existing?.GetAccessTokenBlob();
                var kind = existing?.GetRefreshTokenBlob() is not null ? "refresh" : "access";
                if (blob is not null)
                {
                    try { tokenToRevoke = await tokenProtector.UnprotectAsync(userId.Value, kind, blob, ct); }
                    catch { /* best-effort revocation */ }
                }
            }

            var result = await dispatcher.SendAsync(new DisconnectGoogleChatInboxCommand(
                string.IsNullOrWhiteSpace(idempotencyKey) ? Guid.CreateVersion7().ToString("N") : idempotencyKey), ct);

            if (result.IsSuccess && !string.IsNullOrWhiteSpace(tokenToRevoke))
                await oauthService.RevokeTokenBestEffortAsync(tokenToRevoke, ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("DisconnectGoogleChatInbox")
        .Produces<GoogleChatDisconnectedDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/spaces", async (
            int? pageSize,
            string? pageToken,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new ListGoogleChatSpacesQuery(pageSize ?? 25, pageToken), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ListGoogleChatSpaces")
        .Produces<GoogleChatSpacesPageDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status412PreconditionFailed);

        group.MapGet("/spaces/{spaceId}/messages", async (
            string spaceId,
            int? pageSize,
            string? pageToken,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new ListGoogleChatMessagesQuery(spaceId, pageSize ?? 30, pageToken), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ListGoogleChatMessages")
        .Produces<GoogleChatMessagesPageDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status412PreconditionFailed);

        group.MapPost("/spaces/{spaceId}/messages", async (
            string spaceId,
            [FromBody] SendGoogleChatMessageRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            IServerAuthorizationService authz,
            IApplicationUserRepository userRepository,
            IGoogleChatUserApiClient chatApiClient,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(spaceId) || string.IsNullOrWhiteSpace(body.Text) || body.Text.Length > 4096)
                return Error.Validation("GCHAT_MESSAGE_INVALID", "Message text must be between 1 and 4096 characters.").ToProblemResult(actorContext.CorrelationId);

            var decision = await authz.AuthorizeAsync(new AuthorizationRequest("Integrations.SendGoogleChatMessage", true, nameof(GoogleChatConnection), spaceId), ct);
            if (!decision.IsAllowed)
                return Error.Forbidden(decision.DenialCode ?? "AUTHZ_DENIED", decision.DenialReason ?? "Access denied.").ToProblemResult(actorContext.CorrelationId);

            var userId = await userRepository.ResolveActorUserIdAsync(actorContext.ActorId, actorContext.SessionId, ct);
            if (!userId.HasValue)
                return Error.Unauthorized("AUTHZ_ACTOR_UNKNOWN", "Authenticated user could not be resolved.").ToProblemResult(actorContext.CorrelationId);

            var effectiveIdempotencyKey = string.IsNullOrWhiteSpace(idempotencyKey) ? Guid.CreateVersion7().ToString("N") : idempotencyKey.Trim();
            var sent = await chatApiClient.SendMessageAsync(userId.Value, spaceId.Trim(), body.Text.Trim(), body.ThreadName, ct, effectiveIdempotencyKey);
            if (sent.IsFailure)
                return sent.Error.ToProblemResult(actorContext.CorrelationId);

            var result = await dispatcher.SendAsync(new SendGoogleChatMessageCommand(
                spaceId.Trim(),
                sent.Value,
                effectiveIdempotencyKey), ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("SendGoogleChatMessage")
        .RequireRateLimiting(RateLimitingExtensions.GoogleChatWritePolicy)
        .Produces<GoogleChatMessageDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/spaces/{spaceId}/read-state", async (
            string spaceId,
            [FromBody] MarkGoogleChatSpaceReadRequest? body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            IServerAuthorizationService authz,
            IApplicationUserRepository userRepository,
            IGoogleChatUserApiClient chatApiClient,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            TimeProvider timeProvider,
            CancellationToken ct) =>
        {
            var decision = await authz.AuthorizeAsync(new AuthorizationRequest("Integrations.MarkGoogleChatSpaceRead", true, nameof(GoogleChatConnection), spaceId), ct);
            if (!decision.IsAllowed)
                return Error.Forbidden(decision.DenialCode ?? "AUTHZ_DENIED", decision.DenialReason ?? "Access denied.").ToProblemResult(actorContext.CorrelationId);

            var userId = await userRepository.ResolveActorUserIdAsync(actorContext.ActorId, actorContext.SessionId, ct);
            if (!userId.HasValue)
                return Error.Unauthorized("AUTHZ_ACTOR_UNKNOWN", "Authenticated user could not be resolved.").ToProblemResult(actorContext.CorrelationId);

            var readTime = body?.ReadTimeUtc ?? timeProvider.GetUtcNow();
            var marked = await chatApiClient.MarkSpaceReadAsync(userId.Value, spaceId.Trim(), readTime, ct);
            if (marked.IsFailure)
                return marked.Error.ToProblemResult(actorContext.CorrelationId);

            var result = await dispatcher.SendAsync(new MarkGoogleChatSpaceReadCommand(
                spaceId.Trim(),
                marked.Value,
                string.IsNullOrWhiteSpace(idempotencyKey) ? Guid.CreateVersion7().ToString("N") : idempotencyKey), ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("MarkGoogleChatSpaceRead")
        .Produces<GoogleChatReadStateDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        return group;
    }
}
