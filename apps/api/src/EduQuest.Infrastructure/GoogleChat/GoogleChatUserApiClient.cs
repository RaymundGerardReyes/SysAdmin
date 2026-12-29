using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Domain.Common;
using EduQuest.Infrastructure.Observability;
using Microsoft.Extensions.Logging;

namespace EduQuest.Infrastructure.GoogleChat;

public sealed class GoogleChatUserApiClient(
    IHttpClientFactory httpClientFactory,
    GoogleChatUserTokenService tokenService,
    GoogleChatMemberNameResolver memberNameResolver,
    ILogger<GoogleChatUserApiClient> logger)
    : IGoogleChatUserApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<Result<GoogleChatSpacesPageDto>> ListSpacesAsync(
        Guid applicationUserId,
        int pageSize,
        string? pageToken,
        CancellationToken ct)
    {
        var tokenResult = await tokenService.GetValidAccessTokenAsync(applicationUserId, ct);
        if (tokenResult.IsFailure) return tokenResult.Error;

        var auth = tokenResult.Value;
        var clamped = Math.Clamp(pageSize, 1, 50);
        var url = $"spaces?pageSize={clamped}";
        if (!string.IsNullOrWhiteSpace(pageToken))
            url += $"&pageToken={Uri.EscapeDataString(pageToken)}";

        using var client = httpClientFactory.CreateClient("GoogleChatUserApi");
        using var req = CreateAuthorizedRequest(HttpMethod.Get, url, auth.AccessToken);
        using var resp = await client.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode)
            return await LogAndMapFailureAsync(resp, "ListSpaces", "GCHAT_LIST_SPACES_FAILED", "Failed to load Google Chat spaces.", null, auth, ct);

        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        var spaces = new List<GoogleChatSpaceDto>();
        if (doc.RootElement.TryGetProperty("spaces", out var arr) && arr.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in arr.EnumerateArray())
            {
                var name = item.TryGetProperty("name", out var n) ? n.GetString() ?? string.Empty : string.Empty;
                if (string.IsNullOrWhiteSpace(name)) continue;
                var spaceId = name.StartsWith("spaces/", StringComparison.Ordinal) ? name["spaces/".Length..] : name;
                var spaceType = item.TryGetProperty("spaceType", out var st) ? st.GetString() ?? "SPACE" : "SPACE";
                var displayName = item.TryGetProperty("displayName", out var dn) ? dn.GetString() : null;
                string? counterpartyUser = null;
                if (string.IsNullOrWhiteSpace(displayName))
                {
                    var resolved = await memberNameResolver.ResolveUnnamedSpaceAsync(
                        client, auth.AccessToken, spaceId, name, spaceType, auth.GoogleSubject, auth.GoogleEmail, ct);
                    displayName = resolved.DisplayName;
                    counterpartyUser = resolved.CounterpartyUserResourceName;
                }

                var lastActive = GoogleChatApiResponseMapper.ParseOptionalTimestamp(item, "lastActiveTime");
                var lastRead = await GoogleChatApiResponseMapper.TryGetSpaceReadTimeAsync(client, auth.AccessToken, spaceId, ct);
                var hasUnread = lastActive.HasValue && (!lastRead.HasValue || lastActive.Value > lastRead.Value);

                spaces.Add(new GoogleChatSpaceDto(
                    spaceId, name, displayName, spaceType, hasUnread, lastActive, lastRead, counterpartyUser));
            }
        }

        var nextToken = doc.RootElement.TryGetProperty("nextPageToken", out var nt) ? nt.GetString() : null;
        return new GoogleChatSpacesPageDto(spaces, spaces.Count(s => s.HasUnread), nextToken);
    }

    public async Task<Result<GoogleChatMessagesPageDto>> ListMessagesAsync(
        Guid applicationUserId,
        string spaceId,
        int pageSize,
        string? pageToken,
        CancellationToken ct)
    {
        var tokenResult = await tokenService.GetValidAccessTokenAsync(applicationUserId, ct);
        if (tokenResult.IsFailure) return tokenResult.Error;

        var auth = tokenResult.Value;
        var clamped = Math.Clamp(pageSize, 1, 50);
        var url = $"spaces/{Uri.EscapeDataString(spaceId)}/messages?pageSize={clamped}&orderBy=createTime%20desc";
        if (!string.IsNullOrWhiteSpace(pageToken))
            url += $"&pageToken={Uri.EscapeDataString(pageToken)}";

        using var client = httpClientFactory.CreateClient("GoogleChatUserApi");
        using var req = CreateAuthorizedRequest(HttpMethod.Get, url, auth.AccessToken);
        using var resp = await client.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode)
            return await LogAndMapFailureAsync(resp, "ListMessages", "GCHAT_LIST_MESSAGES_FAILED", "Failed to load Google Chat messages.", $"spaces/{spaceId}", auth, ct);

        var userLabels = await memberNameResolver.LoadUserLabelsByResourceNameAsync(
            auth.GoogleSubject, auth.GoogleEmail, ct);

        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        var messages = new List<GoogleChatMessageDto>();
        if (doc.RootElement.TryGetProperty("messages", out var arr) && arr.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in arr.EnumerateArray())
            {
                var parsed = GoogleChatApiResponseMapper.ParseMessage(item);
                if (parsed.SenderDisplayName == "Workspace Member" &&
                    userLabels.TryGetValue(parsed.SenderName, out var resolvedLabel))
                {
                    parsed = parsed with { SenderDisplayName = resolvedLabel };
                }
                messages.Add(parsed);
            }
        }

        messages.Reverse();
        var nextToken = doc.RootElement.TryGetProperty("nextPageToken", out var nt) ? nt.GetString() : null;
        return new GoogleChatMessagesPageDto(spaceId, messages, nextToken);
    }

    public async Task<Result<GoogleChatMessageDto>> SendMessageAsync(
        Guid applicationUserId,
        string spaceId,
        string text,
        string? threadName,
        CancellationToken ct,
        string? idempotencyKey = null)
    {
        var tokenResult = await tokenService.GetValidAccessTokenAsync(applicationUserId, ct, requireMessageWriteScope: true);
        if (tokenResult.IsFailure) return tokenResult.Error;

        var auth = tokenResult.Value;
        var payload = string.IsNullOrWhiteSpace(threadName)
            ? (object)new { text }
            : new { text, thread = new { name = threadName } };

        var queryParts = new List<string>(2);
        var derivedRequestId = GoogleChatApiResponseMapper.DeriveDeterministicRequestId(applicationUserId, spaceId, idempotencyKey);
        if (derivedRequestId.HasValue)
            queryParts.Add($"requestId={Uri.EscapeDataString(derivedRequestId.Value.ToString("D"))}");
        if (!string.IsNullOrWhiteSpace(threadName))
            queryParts.Add("messageReplyOption=REPLY_MESSAGE_FALLBACK_TO_NEW_THREAD");

        var url = $"spaces/{Uri.EscapeDataString(spaceId)}/messages";
        if (queryParts.Count > 0)
            url += "?" + string.Join("&", queryParts);

        using var client = httpClientFactory.CreateClient("GoogleChatUserApi");
        using var req = CreateAuthorizedRequest(HttpMethod.Post, url, auth.AccessToken);
        req.Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json");

        using var resp = await client.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode)
            return await LogAndMapFailureAsync(resp, "SendMessage", "GCHAT_SEND_MESSAGE_FAILED", "Failed to send Google Chat message.", $"spaces/{spaceId}", auth, ct);

        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        return GoogleChatApiResponseMapper.ParseMessage(doc.RootElement);
    }

    public async Task<Result<DateTimeOffset>> MarkSpaceReadAsync(
        Guid applicationUserId,
        string spaceId,
        DateTimeOffset readTimeUtc,
        CancellationToken ct)
    {
        var tokenResult = await tokenService.GetValidAccessTokenAsync(applicationUserId, ct);
        if (tokenResult.IsFailure) return tokenResult.Error;

        var url = $"users/me/spaces/{Uri.EscapeDataString(spaceId)}/spaceReadState?updateMask=lastReadTime";
        var payload = new { lastReadTime = readTimeUtc.UtcDateTime.ToString("O") };

        using var client = httpClientFactory.CreateClient("GoogleChatUserApi");
        using var req = CreateAuthorizedRequest(HttpMethod.Patch, url, tokenResult.Value.AccessToken);
        req.Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json");

        using var resp = await client.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode)
            return await LogAndMapFailureAsync(resp, "MarkSpaceRead", "GCHAT_MARK_READ_FAILED", "Failed to update Google Chat read state.", $"spaces/{spaceId}", tokenResult.Value, ct);

        return readTimeUtc;
    }

    private async Task<Error> LogAndMapFailureAsync(
        HttpResponseMessage resp,
        string operation,
        string code,
        string message,
        string? spaceResource,
        GoogleChatUserAccessToken auth,
        CancellationToken ct)
    {
        var errBody = await resp.Content.ReadAsStringAsync(ct);
        var parsed = GoogleChatApiResponseMapper.ParseGoogleError(errBody);
        logger.LogWarning(
            "Google Chat {Pathway}.{Operation} failed (HttpStatus={StatusCode}, GoogleStatus={GoogleStatus}, Reason={Reason}, Project={ProjectNumber}, Space={Space}, Sender={SenderEmail}): {Detail}",
            "Inbox",
            operation,
            (int)resp.StatusCode,
            parsed.Status ?? "unknown",
            parsed.Reason ?? "none",
            tokenService.ActiveGcpProjectNumber ?? "unknown",
            SensitiveLogMasker.MaskToken(spaceResource ?? "spaces/*"),
            SensitiveLogMasker.MaskEmail(auth.GoogleEmail),
            parsed.Message ?? "no error message");
        return GoogleChatApiResponseMapper.MapApiFailure(
            resp.StatusCode, code, message, errBody, tokenService.ActiveGcpProjectNumber, auth.GoogleEmail);
    }

    private static HttpRequestMessage CreateAuthorizedRequest(HttpMethod method, string relativeUrl, string accessToken)
    {
        var req = new HttpRequestMessage(method, relativeUrl);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return req;
    }
}
