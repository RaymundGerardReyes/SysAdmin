using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Integrations.ZohoBigin;
using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.GoogleChat;
using EduQuest.Domain.Integrations.ZohoBigin;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Integrations;

public static class ZohoBiginEndpoints
{
    public sealed record ConnectZohoBiginRequest(
        string DataCenter,
        string AuthorizationCode,
        string? RedirectUri = null,
        bool IsSelfClient = false);

    public sealed record SyncZohoBiginRequest(bool FullBackfill = false);

    public static RouteGroupBuilder MapZohoBiginEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/integrations/zoho-bigin")
            .WithTags("Integrations.ZohoBigin");

        group.MapGet("/status", async (
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new GetZohoBiginStatusQuery(), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("GetZohoBiginStatus")
        .Produces<ZohoBiginStatusDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/oauth-authorize-url", async (
            string? dataCenter,
            string? redirectUri,
            IServerAuthorizationService authz,
            IZohoBiginOAuthService oauthService,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var decision = await authz.AuthorizeAsync(
                new AuthorizationRequest("Integrations.ManageZohoBigin", false, nameof(ZohoBiginConnection), ZohoBiginConnection.SingletonKey), ct);
            if (!decision.IsAllowed)
                return Error.Forbidden(decision.DenialCode ?? "AUTHZ_DENIED", decision.DenialReason ?? "Access denied.").ToProblemResult(actorContext.CorrelationId);

            var dc = ZohoBiginRegionEndpoints.TryParse(dataCenter, out var parsed) ? parsed : ZohoBiginDataCenter.Us;
            var urlRes = oauthService.BuildAuthorizeUrl(dc, redirectUri);
            return urlRes.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("GetZohoBiginAuthorizeUrl")
        .Produces<ZohoBiginAuthorizeUrlDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/connect", async (
            [FromBody] ConnectZohoBiginRequest body,
            [FromHeader(Name = "X-Requested-With")] string? requestedWith,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            IServerAuthorizationService authz,
            IApplicationUserRepository userRepository,
            IZohoBiginConnectionRepository connectionRepository,
            IZohoBiginOAuthService oauthService,
            IZohoBiginTokenProtector tokenProtector,
            IZohoBiginPreflightVerifier preflightVerifier,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            if (!string.Equals(requestedWith, "XmlHttpRequest", StringComparison.OrdinalIgnoreCase))
                return Error.Validation("ZBIGIN_CSRF_HEADER_REQUIRED", "Missing required X-Requested-With: XmlHttpRequest header.").ToProblemResult(actorContext.CorrelationId);

            if (!ZohoBiginRegionEndpoints.TryParse(body.DataCenter, out var dc))
                return Error.Validation("ZBIGIN_DC_INVALID", "Specify a valid Zoho Bigin Data Center (Us, Eu, Au, In, Cn, Jp, Sa, Ca).").ToProblemResult(actorContext.CorrelationId);

            var decision = await authz.AuthorizeAsync(
                new AuthorizationRequest("Integrations.ManageZohoBigin", true, nameof(ZohoBiginConnection), ZohoBiginConnection.SingletonKey), ct);
            if (!decision.IsAllowed)
                return Error.Forbidden(decision.DenialCode ?? "AUTHZ_DENIED", decision.DenialReason ?? "Access denied.").ToProblemResult(actorContext.CorrelationId);

            var userId = await userRepository.ResolveActorUserIdAsync(actorContext.ActorId, actorContext.SessionId, ct);
            if (!userId.HasValue)
                return Error.Unauthorized("AUTHZ_ACTOR_UNKNOWN", "Authenticated user could not be resolved.").ToProblemResult(actorContext.CorrelationId);

            var exchange = await oauthService.ExchangeAuthorizationCodeAsync(dc, body.AuthorizationCode, body.RedirectUri, body.IsSelfClient, ct);
            if (exchange.IsFailure)
                return exchange.Error.ToProblemResult(actorContext.CorrelationId);

            var existing = await connectionRepository.GetSingletonAsync(ct);
            var keyId = existing?.Id ?? Guid.CreateVersion7();

            var protectedAccess = await tokenProtector.ProtectAsync(keyId, "access", exchange.Value.AccessToken, ct);
            ProtectedTokenBlob? protectedRefresh = !string.IsNullOrWhiteSpace(exchange.Value.RefreshToken)
                ? await tokenProtector.ProtectAsync(keyId, "refresh", exchange.Value.RefreshToken, ct)
                : null;

            var preflight = await preflightVerifier.VerifyWithTokenAsync(dc, exchange.Value.AccessToken, ct);
            var result = await dispatcher.SendAsync(new ConnectZohoBiginCommand(
                keyId,
                userId.Value,
                dc,
                exchange.Value.GrantedScopes,
                protectedAccess,
                exchange.Value.AccessTokenExpiresAtUtc,
                protectedRefresh,
                preflight.IsSuccess ? preflight.Value : null,
                string.IsNullOrWhiteSpace(idempotencyKey) ? Guid.CreateVersion7().ToString("N") : idempotencyKey), ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ConnectZohoBigin")
        .Produces<ZohoBiginStatusDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapDelete("/connection", async (
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            IZohoBiginConnectionRepository connectionRepository,
            IZohoBiginTokenProtector tokenProtector,
            IZohoBiginOAuthService oauthService,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            string? tokenToRevoke = null;
            var dc = ZohoBiginDataCenter.Us;
            var existing = await connectionRepository.GetSingletonAsync(ct);
            if (existing is not null)
            {
                dc = existing.DataCenter;
                var blob = existing.GetRefreshTokenBlob() ?? existing.GetAccessTokenBlob();
                var kind = existing.GetRefreshTokenBlob() is not null ? "refresh" : "access";
                if (blob is not null)
                {
                    try { tokenToRevoke = await tokenProtector.UnprotectAsync(existing.Id, kind, blob, ct); }
                    catch { /* best effort */ }
                }
            }

            var result = await dispatcher.SendAsync(new DisconnectZohoBiginCommand(
                string.IsNullOrWhiteSpace(idempotencyKey) ? Guid.CreateVersion7().ToString("N") : idempotencyKey), ct);

            if (result.IsSuccess && !string.IsNullOrWhiteSpace(tokenToRevoke))
                await oauthService.RevokeTokenBestEffortAsync(dc, tokenToRevoke, ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("DisconnectZohoBigin")
        .Produces<ZohoBiginDisconnectedDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/preflight", async (
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            IServerAuthorizationService authz,
            IZohoBiginPreflightVerifier preflightVerifier,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var decision = await authz.AuthorizeAsync(
                new AuthorizationRequest("Integrations.ManageZohoBigin", true, nameof(ZohoBiginConnection), ZohoBiginConnection.SingletonKey), ct);
            if (!decision.IsAllowed)
                return Error.Forbidden(decision.DenialCode ?? "AUTHZ_DENIED", decision.DenialReason ?? "Access denied.").ToProblemResult(actorContext.CorrelationId);

            var preflight = await preflightVerifier.VerifyActiveConnectionAsync(ct);
            if (preflight.IsFailure)
                return preflight.Error.ToProblemResult(actorContext.CorrelationId);

            var saved = await dispatcher.SendAsync(new RecordZohoBiginPreflightCommand(
                preflight.Value,
                string.IsNullOrWhiteSpace(idempotencyKey) ? Guid.CreateVersion7().ToString("N") : idempotencyKey), ct);

            return saved.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("RunZohoBiginPreflight")
        .Produces<ZohoBiginPreflightReportDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/sync", async (
            [FromBody] SyncZohoBiginRequest? body,
            IServerAuthorizationService authz,
            IZohoBiginSyncOrchestrator orchestrator,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var decision = await authz.AuthorizeAsync(
                new AuthorizationRequest("Integrations.SyncZohoBiginNow", true, nameof(ZohoBiginConnection), ZohoBiginConnection.SingletonKey), ct);
            if (!decision.IsAllowed)
                return Error.Forbidden(decision.DenialCode ?? "AUTHZ_DENIED", decision.DenialReason ?? "Access denied.").ToProblemResult(actorContext.CorrelationId);

            var res = await orchestrator.SyncAsync(body?.FullBackfill ?? false, ct);
            return res.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("SyncZohoBiginNow")
        .Produces<ZohoBiginSyncRunResultDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        return group;
    }
}
