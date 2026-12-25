using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using EduQuest.Application.Abstractions.Notifications;
using EduQuest.Domain.Notifications.Deliveries;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.GoogleChat;

public sealed partial class GoogleChatNotificationClient(
    HttpClient httpClient,
    IOptions<GoogleChatOptions> options,
    IGoogleChatAccessTokenProvider tokenProvider,
    ILogger<GoogleChatNotificationClient> logger)
    : IGoogleChatNotificationClient
{
    public const string ChatBotScope = "https://www.googleapis.com/auth/chat.bot";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [GeneratedRegex("^client-[a-z0-9-]{1,56}$", RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex ClientMessageIdRegex();

    public async Task<GoogleChatSendResult> SendCredentialReleaseNoticeAsync(
        GoogleChatCredentialNoticeRequest request,
        CancellationToken ct)
    {
        var cfg = options.Value;
        if (!cfg.Enabled)
        {
            return new GoogleChatSendResult(
                GoogleChatDeliveryOutcome.NotConfigured,
                IsRetryable: false,
                SpaceName: request.KnownDirectMessageSpaceName,
                MessageResourceName: null,
                ErrorCode: "GOOGLE_CHAT_DISABLED",
                SafeErrorMessage: "Google Chat external delivery is disabled by configuration.");
        }

        if (!EmployeeChatIdentity.IsValidUserResourceName(request.RecipientChatUserResourceName))
        {
            return new GoogleChatSendResult(
                GoogleChatDeliveryOutcome.InvalidUserResource,
                IsRetryable: false,
                SpaceName: null,
                MessageResourceName: null,
                ErrorCode: "GOOGLE_CHAT_INVALID_USER_RESOURCE",
                SafeErrorMessage: "Recipient Google Chat identifier must be canonical numeric 'users/{numeric_id}'.");
        }

        if (!cfg.HasCredentialsConfigured)
        {
            return new GoogleChatSendResult(
                GoogleChatDeliveryOutcome.NotConfigured,
                IsRetryable: false,
                SpaceName: request.KnownDirectMessageSpaceName,
                MessageResourceName: null,
                ErrorCode: "GOOGLE_CHAT_CREDENTIALS_MISSING",
                SafeErrorMessage: "Google Chat app credentials are not configured.");
        }

        string accessToken;
        try
        {
            accessToken = await tokenProvider.AcquireBotAccessTokenAsync(cfg, ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Google Chat bot credential acquisition failed.");
            return new GoogleChatSendResult(
                GoogleChatDeliveryOutcome.AuthenticationFailed,
                IsRetryable: true,
                SpaceName: request.KnownDirectMessageSpaceName,
                MessageResourceName: null,
                ErrorCode: "GOOGLE_CHAT_AUTH_FAILED",
                SafeErrorMessage: "Failed to acquire Google Chat app access token.");
        }

        var spaceName = EmployeeChatIdentity.IsValidSpaceName(request.KnownDirectMessageSpaceName)
            ? request.KnownDirectMessageSpaceName!.Trim()
            : null;

        if (spaceName is null)
        {
            var findResult = await FindDirectMessageSpaceAsync(
                request.RecipientChatUserResourceName.Trim(), accessToken, ct);
            if (findResult.Outcome != GoogleChatDeliveryOutcome.Delivered || string.IsNullOrWhiteSpace(findResult.SpaceName))
            {
                return findResult;
            }
            spaceName = findResult.SpaceName;
        }

        var text = GoogleChatMessageBuilder.BuildCredentialReleaseText(
            request, cfg.PortalBaseUrl, cfg.ResolveMarkupSyntax());

        var query = $"requestId={Uri.EscapeDataString(request.RequestId.ToString("D"))}";
        if (!string.IsNullOrWhiteSpace(request.ClientAssignedMessageId) &&
            ClientMessageIdRegex().IsMatch(request.ClientAssignedMessageId.Trim()))
        {
            query += $"&messageId={Uri.EscapeDataString(request.ClientAssignedMessageId.Trim())}";
        }

        using var createReq = new HttpRequestMessage(HttpMethod.Post, $"{spaceName}/messages?{query}");
        createReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        createReq.Content = JsonContent.Create(new { text }, options: JsonOptions);

        HttpResponseMessage createResp;
        try
        {
            createResp = await httpClient.SendAsync(createReq, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(ex, "Transient HTTP error sending Google Chat message to {SpaceName}.", spaceName);
            return new GoogleChatSendResult(
                GoogleChatDeliveryOutcome.TransientFailure,
                IsRetryable: true,
                SpaceName: spaceName,
                MessageResourceName: null,
                ErrorCode: "GOOGLE_CHAT_NETWORK_ERROR",
                SafeErrorMessage: "Transient network error communicating with Google Chat API.");
        }

        using (createResp)
        {
            if (createResp.IsSuccessStatusCode)
            {
                var payload = await createResp.Content.ReadFromJsonAsync<ChatMessageResponse>(JsonOptions, ct);
                return new GoogleChatSendResult(
                    GoogleChatDeliveryOutcome.Delivered,
                    IsRetryable: false,
                    SpaceName: spaceName,
                    MessageResourceName: payload?.Name,
                    ErrorCode: null,
                    SafeErrorMessage: null);
            }

            return GoogleChatHttpErrorMapper.MapHttpFailure(createResp.StatusCode, spaceName, isFindDirectMessage: false);
        }
    }

    private async Task<GoogleChatSendResult> FindDirectMessageSpaceAsync(
        string userResourceName,
        string accessToken,
        CancellationToken ct)
    {
        var url = $"spaces:findDirectMessage?name={Uri.EscapeDataString(userResourceName)}";
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        HttpResponseMessage resp;
        try
        {
            resp = await httpClient.SendAsync(req, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(ex, "Transient HTTP error locating Google Chat DM for {UserResource}.", userResourceName);
            return new GoogleChatSendResult(
                GoogleChatDeliveryOutcome.TransientFailure,
                IsRetryable: true,
                SpaceName: null,
                MessageResourceName: null,
                ErrorCode: "GOOGLE_CHAT_NETWORK_ERROR",
                SafeErrorMessage: "Transient network error locating Google Chat direct message space.");
        }

        using (resp)
        {
            if (resp.IsSuccessStatusCode)
            {
                var space = await resp.Content.ReadFromJsonAsync<ChatSpaceResponse>(JsonOptions, ct);
                if (EmployeeChatIdentity.IsValidSpaceName(space?.Name))
                {
                    return new GoogleChatSendResult(
                        GoogleChatDeliveryOutcome.Delivered,
                        IsRetryable: false,
                        SpaceName: space!.Name!.Trim(),
                        MessageResourceName: null,
                        ErrorCode: null,
                        SafeErrorMessage: null);
                }

                return new GoogleChatSendResult(
                    GoogleChatDeliveryOutcome.TransientFailure,
                    IsRetryable: true,
                    SpaceName: null,
                    MessageResourceName: null,
                    ErrorCode: "GOOGLE_CHAT_SPACE_RESPONSE_INVALID",
                    SafeErrorMessage: "Google Chat API returned an invalid space resource name.");
            }

            return GoogleChatHttpErrorMapper.MapHttpFailure(resp.StatusCode, spaceName: null, isFindDirectMessage: true);
        }
    }

    private sealed record ChatSpaceResponse(string? Name);
    private sealed record ChatMessageResponse(string? Name);
}
