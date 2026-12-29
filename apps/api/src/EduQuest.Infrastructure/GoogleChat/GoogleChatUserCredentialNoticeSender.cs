using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Application.Abstractions.Notifications;
using EduQuest.Domain.Notifications.Deliveries;
using EduQuest.Infrastructure.Observability;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.GoogleChat;

public sealed partial class GoogleChatUserCredentialNoticeSender(
    IHttpClientFactory httpClientFactory,
    GoogleChatUserTokenService tokenService,
    IOptions<GoogleChatOptions> chatOptions,
    IConfiguration configuration,
    ILogger<GoogleChatUserCredentialNoticeSender> logger)
    : IGoogleChatUserCredentialNoticeSender
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [GeneratedRegex("^client-[a-z0-9-]{1,56}$", RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex ClientMessageIdRegex();

    public async Task<GoogleChatUserSendResult> SendCredentialReleaseNoticeAsUserAsync(
        GoogleChatUserCredentialNoticeRequest request,
        CancellationToken ct)
    {
        var tokenResult = await tokenService.GetValidAccessTokenAsync(request.IssuerApplicationUserId, ct, requireMessageWriteScope: true);
        if (tokenResult.IsFailure)
        {
            var isAuthOrScope = tokenResult.Error.Code is "GCHAT_REAUTH_REQUIRED" or "GCHAT_WRITE_SCOPE_MISSING";
            return new GoogleChatUserSendResult(new GoogleChatSendResult(
                Outcome: isAuthOrScope ? GoogleChatDeliveryOutcome.AuthenticationFailed : GoogleChatDeliveryOutcome.NotConfigured,
                IsRetryable: false,
                SpaceName: request.KnownDirectMessageSpaceName,
                MessageResourceName: null,
                ErrorCode: isAuthOrScope ? tokenResult.Error.Code : "GOOGLE_CHAT_SENDER_NOT_CONNECTED",
                SafeErrorMessage: isAuthOrScope
                    ? tokenResult.Error.Message
                    : "Issuing admin has not connected their Personal Google Chat Inbox. Connect it in the bottom-right widget or configure the Workspace Chat Bot."));
        }

        var auth = tokenResult.Value;
        using var client = httpClientFactory.CreateClient("GoogleChatUserApi");

        var spaceName = EmployeeChatIdentity.IsValidSpaceName(request.KnownDirectMessageSpaceName)
            ? request.KnownDirectMessageSpaceName!.Trim()
            : null;

        if (spaceName is null)
        {
            var dmResult = await FindOrSetupDirectMessageSpaceAsync(client, auth, request, ct);
            if (dmResult.Outcome != GoogleChatDeliveryOutcome.Delivered || string.IsNullOrWhiteSpace(dmResult.SpaceName))
                return new GoogleChatUserSendResult(dmResult);
            spaceName = dmResult.SpaceName;
        }

        var resolvedUserResource = EmployeeChatIdentity.IsValidUserResourceName(request.RecipientChatUserResourceName)
            ? request.RecipientChatUserResourceName!.Trim()
            : null;

        if (resolvedUserResource is null && spaceName.StartsWith("spaces/", StringComparison.Ordinal))
        {
            var spaceId = spaceName["spaces/".Length..];
            resolvedUserResource = await GoogleChatMemberNameResolver.TryDiscoverCounterpartyUserResourceAsync(
                client, auth.AccessToken, spaceId, auth.GoogleSubject, logger, ct);
        }

        var notice = new GoogleChatCredentialNoticeRequest(
            RequestId: request.RequestId,
            RecipientChatUserResourceName: resolvedUserResource ?? string.Empty,
            KnownDirectMessageSpaceName: spaceName,
            RecipientDisplayName: request.RecipientDisplayName,
            ServiceName: request.ServiceName,
            AccountIdentifier: request.AccountIdentifier,
            AccessRole: request.AccessRole,
            ExpiresAtUtc: request.ExpiresAtUtc,
            PortalReleasePath: request.PortalReleasePath,
            ClientAssignedMessageId: request.ClientAssignedMessageId);

        var portalBaseUrl = ResolvePortalBaseUrl();
        var text = GoogleChatMessageBuilder.BuildUserAuthCredentialReleaseText(notice, portalBaseUrl);

        var query = $"requestId={Uri.EscapeDataString(request.RequestId.ToString("D"))}";
        if (!string.IsNullOrWhiteSpace(request.ClientAssignedMessageId) &&
            ClientMessageIdRegex().IsMatch(request.ClientAssignedMessageId.Trim()))
        {
            query += $"&messageId={Uri.EscapeDataString(request.ClientAssignedMessageId.Trim())}";
        }

        using var createReq = new HttpRequestMessage(HttpMethod.Post, $"{spaceName}/messages?{query}");
        createReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        createReq.Content = JsonContent.Create(new { text }, options: JsonOptions);

        HttpResponseMessage createResp;
        try
        {
            createResp = await client.SendAsync(createReq, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(ex, "Transient HTTP error sending user-auth Google Chat notice to {SpaceName}.", spaceName);
            return new GoogleChatUserSendResult(new GoogleChatSendResult(
                GoogleChatDeliveryOutcome.TransientFailure, true, spaceName, null,
                "GOOGLE_CHAT_NETWORK_ERROR", "Transient network error communicating with Google Chat API."));
        }

        using (createResp)
        {
            var body = await createResp.Content.ReadAsStringAsync(ct);
            if (createResp.IsSuccessStatusCode)
            {
                var payload = JsonSerializer.Deserialize<ChatMessageResponse>(body, JsonOptions);
                return new GoogleChatUserSendResult(
                    new GoogleChatSendResult(
                        GoogleChatDeliveryOutcome.Delivered, false, spaceName, payload?.Name, null, null),
                    resolvedUserResource);
            }

            return new GoogleChatUserSendResult(
                MapSendFailure(createResp.StatusCode, spaceName, auth, body),
                resolvedUserResource);
        }
    }

    private async Task<GoogleChatSendResult> FindOrSetupDirectMessageSpaceAsync(
        HttpClient client,
        GoogleChatUserAccessToken auth,
        GoogleChatUserCredentialNoticeRequest request,
        CancellationToken ct)
    {
        var targetUser = EmployeeChatIdentity.IsValidUserResourceName(request.RecipientChatUserResourceName)
            ? request.RecipientChatUserResourceName!.Trim()
            : $"users/{request.RecipientWorkEmail.Trim().ToLowerInvariant()}";

        var findUrl = $"spaces:findDirectMessage?name={Uri.EscapeDataString(targetUser)}";
        using var findReq = new HttpRequestMessage(HttpMethod.Get, findUrl);
        findReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        HttpResponseMessage findResp;
        try
        {
            findResp = await client.SendAsync(findReq, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(ex, "Transient error locating Google Chat DM for {TargetUser}.", targetUser);
            return new GoogleChatSendResult(
                GoogleChatDeliveryOutcome.TransientFailure, true, null, null,
                "GOOGLE_CHAT_NETWORK_ERROR", "Transient network error locating Google Chat DM space.");
        }

        using (findResp)
        {
            var body = await findResp.Content.ReadAsStringAsync(ct);
            if (findResp.IsSuccessStatusCode)
            {
                var space = JsonSerializer.Deserialize<ChatSpaceResponse>(body, JsonOptions);
                if (EmployeeChatIdentity.IsValidSpaceName(space?.Name))
                    return new GoogleChatSendResult(GoogleChatDeliveryOutcome.Delivered, false, space!.Name!.Trim(), null, null, null);
            }

            if (findResp.StatusCode == HttpStatusCode.NotFound)
            {
                var detail = GoogleChatApiResponseMapper.TryExtractGoogleErrorMessage(body);
                if (GoogleChatApiResponseMapper.IsChatAppNotFound(detail))
                {
                    return new GoogleChatSendResult(
                        GoogleChatDeliveryOutcome.NotConfigured, false, null, null,
                        "GOOGLE_CHAT_APP_NOT_CONFIGURED",
                        GoogleChatApiResponseMapper.BuildAppNotConfiguredDetail(detail!, tokenService.ActiveGcpProjectNumber, auth.GoogleEmail));
                }

                var setupSpace = await TrySetupDirectMessageAsync(client, auth.AccessToken, targetUser, ct);
                if (!string.IsNullOrWhiteSpace(setupSpace))
                    return new GoogleChatSendResult(GoogleChatDeliveryOutcome.Delivered, false, setupSpace, null, null, null);

                return new GoogleChatSendResult(
                    GoogleChatDeliveryOutcome.DirectMessageNotInitialized, false, null, null,
                    "CHAT_DM_NOT_INITIALIZED",
                    $"No existing Google Chat DM found for {request.RecipientWorkEmail}. Start a DM in Google Chat or link an existing DM space below, then re-issue.");
            }

            return MapSendFailure(findResp.StatusCode, null, auth, body);
        }
    }

    private static async Task<string?> TrySetupDirectMessageAsync(
        HttpClient client,
        string accessToken,
        string targetUser,
        CancellationToken ct)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, "spaces:setup");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            req.Content = JsonContent.Create(new
            {
                space = new { spaceType = "DIRECT_MESSAGE" },
                memberships = new[] { new { member = new { name = targetUser, type = "HUMAN" } } }
            }, options: JsonOptions);

            using var resp = await client.SendAsync(req, ct);
            if (!resp.IsSuccessStatusCode) return null;
            var space = await resp.Content.ReadFromJsonAsync<ChatSpaceResponse>(JsonOptions, ct);
            return EmployeeChatIdentity.IsValidSpaceName(space?.Name) ? space!.Name!.Trim() : null;
        }
        catch
        {
            return null;
        }
    }

    private GoogleChatSendResult MapSendFailure(HttpStatusCode status, string? spaceName, GoogleChatUserAccessToken auth, string? body)
    {
        var result = GoogleChatApiResponseMapper.MapUserOutboxSendFailure(status, spaceName, body, out var parsed, tokenService.ActiveGcpProjectNumber, auth.GoogleEmail);
        logger.LogWarning(
            "Google Chat Outbox.SendNotice failed (HttpStatus={StatusCode}, GoogleStatus={GoogleStatus}, Reason={Reason}, Project={Project}, Space={Space}, Sender={SenderEmail}): {Detail}",
            (int)status, parsed.Status ?? "unknown", parsed.Reason ?? "none", tokenService.ActiveGcpProjectNumber ?? "unknown", SensitiveLogMasker.MaskToken(spaceName ?? "spaces/*"), SensitiveLogMasker.MaskEmail(auth.GoogleEmail), parsed.Message ?? "no error message");
        return result;
    }

    private string ResolvePortalBaseUrl()
    {
        if (!string.IsNullOrWhiteSpace(chatOptions.Value.PortalBaseUrl))
            return chatOptions.Value.PortalBaseUrl.Trim().TrimEnd('/');

        var appUrl = configuration["NEXT_PUBLIC_APP_URL"];
        if (!string.IsNullOrWhiteSpace(appUrl))
            return appUrl.Trim().TrimEnd('/');

        var corsFirst = configuration["Cors:AllowedOrigins:0"]
            ?? configuration["CORS_ALLOWED_ORIGINS"]?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(corsFirst))
            return corsFirst.Trim().TrimEnd('/');

        return "http://localhost:3000";
    }

    private sealed record ChatSpaceResponse(string? Name);
    private sealed record ChatMessageResponse(string? Name);
}
