using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.GoogleChat;
using Microsoft.Extensions.Logging;

namespace EduQuest.Infrastructure.GoogleChat;

public sealed class GoogleChatUserApiClient(
    IHttpClientFactory httpClientFactory,
    IGoogleChatConnectionRepository connectionRepository,
    IGoogleChatTokenProtector tokenProtector,
    IGoogleChatOAuthService oauthService,
    TimeProvider timeProvider,
    ILogger<GoogleChatUserApiClient> logger)
    : IGoogleChatUserApiClient
{
    private static readonly ConcurrentDictionary<Guid, SemaphoreSlim> RefreshLocks = new();
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<Result<GoogleChatSpacesPageDto>> ListSpacesAsync(
        Guid applicationUserId,
        int pageSize,
        string? pageToken,
        CancellationToken ct)
    {
        var tokenResult = await GetValidAccessTokenAsync(applicationUserId, ct);
        if (tokenResult.IsFailure) return tokenResult.Error;

        var clamped = Math.Clamp(pageSize, 1, 50);
        var url = $"spaces?pageSize={clamped}";
        if (!string.IsNullOrWhiteSpace(pageToken))
            url += $"&pageToken={Uri.EscapeDataString(pageToken)}";

        using var client = httpClientFactory.CreateClient("GoogleChatUserApi");
        using var req = CreateAuthorizedRequest(HttpMethod.Get, url, tokenResult.Value);
        using var resp = await client.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode)
            return GoogleChatApiResponseMapper.MapApiFailure(resp.StatusCode, "GCHAT_LIST_SPACES_FAILED", "Failed to load Google Chat spaces.");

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
                if (string.IsNullOrWhiteSpace(displayName))
                    displayName = spaceType == "DIRECT_MESSAGE" ? "Direct Message" : spaceId;

                var lastActive = GoogleChatApiResponseMapper.ParseOptionalTimestamp(item, "lastActiveTime");
                var lastRead = await TryGetSpaceReadTimeAsync(client, tokenResult.Value, spaceId, ct);
                var hasUnread = lastActive.HasValue && (!lastRead.HasValue || lastActive.Value > lastRead.Value);

                spaces.Add(new GoogleChatSpaceDto(
                    spaceId, name, displayName, spaceType, hasUnread, lastActive, lastRead));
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
        var tokenResult = await GetValidAccessTokenAsync(applicationUserId, ct);
        if (tokenResult.IsFailure) return tokenResult.Error;

        var clamped = Math.Clamp(pageSize, 1, 50);
        var url = $"spaces/{Uri.EscapeDataString(spaceId)}/messages?pageSize={clamped}&orderBy=createTime%20desc";
        if (!string.IsNullOrWhiteSpace(pageToken))
            url += $"&pageToken={Uri.EscapeDataString(pageToken)}";

        using var client = httpClientFactory.CreateClient("GoogleChatUserApi");
        using var req = CreateAuthorizedRequest(HttpMethod.Get, url, tokenResult.Value);
        using var resp = await client.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode)
            return GoogleChatApiResponseMapper.MapApiFailure(resp.StatusCode, "GCHAT_LIST_MESSAGES_FAILED", "Failed to load Google Chat messages.");

        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        var messages = new List<GoogleChatMessageDto>();
        if (doc.RootElement.TryGetProperty("messages", out var arr) && arr.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in arr.EnumerateArray())
            {
                messages.Add(GoogleChatApiResponseMapper.ParseMessage(item));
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
        CancellationToken ct)
    {
        var tokenResult = await GetValidAccessTokenAsync(applicationUserId, ct);
        if (tokenResult.IsFailure) return tokenResult.Error;

        var payload = string.IsNullOrWhiteSpace(threadName)
            ? (object)new { text }
            : new { text, thread = new { name = threadName } };

        var url = $"spaces/{Uri.EscapeDataString(spaceId)}/messages";
        if (!string.IsNullOrWhiteSpace(threadName))
            url += "?messageReplyOption=REPLY_MESSAGE_FALLBACK_TO_NEW_THREAD";

        using var client = httpClientFactory.CreateClient("GoogleChatUserApi");
        using var req = CreateAuthorizedRequest(HttpMethod.Post, url, tokenResult.Value);
        req.Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json");

        using var resp = await client.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode)
            return GoogleChatApiResponseMapper.MapApiFailure(resp.StatusCode, "GCHAT_SEND_MESSAGE_FAILED", "Failed to send Google Chat message.");

        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        return GoogleChatApiResponseMapper.ParseMessage(doc.RootElement);
    }

    public async Task<Result<DateTimeOffset>> MarkSpaceReadAsync(
        Guid applicationUserId,
        string spaceId,
        DateTimeOffset readTimeUtc,
        CancellationToken ct)
    {
        var tokenResult = await GetValidAccessTokenAsync(applicationUserId, ct);
        if (tokenResult.IsFailure) return tokenResult.Error;

        var url = $"users/me/spaces/{Uri.EscapeDataString(spaceId)}/spaceReadState?updateMask=lastReadTime";
        var payload = new { lastReadTime = readTimeUtc.UtcDateTime.ToString("O") };

        using var client = httpClientFactory.CreateClient("GoogleChatUserApi");
        using var req = CreateAuthorizedRequest(HttpMethod.Patch, url, tokenResult.Value);
        req.Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json");

        using var resp = await client.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode)
            return GoogleChatApiResponseMapper.MapApiFailure(resp.StatusCode, "GCHAT_MARK_READ_FAILED", "Failed to update Google Chat read state.");

        return readTimeUtc;
    }

    private async Task<Result<string>> GetValidAccessTokenAsync(Guid applicationUserId, CancellationToken ct)
    {
        if (!oauthService.IsEnabled)
            return Error.PreconditionFailed("GCHAT_INBOX_DISABLED", "Personal Google Chat Inbox is disabled.");

        var conn = await connectionRepository.GetByUserIdAsync(applicationUserId, ct);
        if (conn is null || conn.Status == GoogleChatConnectionStatus.Disconnected)
            return Error.PreconditionFailed("GCHAT_NOT_CONNECTED", "Google Chat is not connected for this user.");
        if (conn.Status == GoogleChatConnectionStatus.ReauthRequired)
            return Error.Unauthorized("GCHAT_REAUTH_REQUIRED", "Google Chat session expired. Please reconnect.");

        var utcNow = timeProvider.GetUtcNow();
        var accessBlob = conn.GetAccessTokenBlob();
        if (accessBlob is not null && conn.AccessTokenExpiresAtUtc.HasValue && conn.AccessTokenExpiresAtUtc.Value > utcNow.AddMinutes(2))
        {
            return await tokenProtector.UnprotectAsync(applicationUserId, "access", accessBlob, ct);
        }

        var gate = RefreshLocks.GetOrAdd(applicationUserId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        try
        {
            conn = await connectionRepository.GetByUserIdAsync(applicationUserId, ct);
            if (conn is null || conn.Status != GoogleChatConnectionStatus.Connected)
                return Error.Unauthorized("GCHAT_REAUTH_REQUIRED", "Google Chat session expired. Please reconnect.");

            var refreshBlob = conn.GetRefreshTokenBlob();
            if (refreshBlob is null)
            {
                conn.MarkReauthRequired();
                await connectionRepository.SaveChangesDirectAsync(ct);
                return Error.Unauthorized("GCHAT_REAUTH_REQUIRED", "Google Chat refresh token is missing. Please reconnect.");
            }

            var refreshToken = await tokenProtector.UnprotectAsync(applicationUserId, "refresh", refreshBlob, ct);
            var refreshed = await oauthService.RefreshAccessTokenAsync(refreshToken, ct);
            if (refreshed.IsFailure)
            {
                if (refreshed.Error.Code == "GCHAT_REAUTH_REQUIRED")
                {
                    conn.MarkReauthRequired();
                    await connectionRepository.SaveChangesDirectAsync(ct);
                }
                return refreshed.Error;
            }

            var protectedAccess = await tokenProtector.ProtectAsync(applicationUserId, "access", refreshed.Value.AccessToken, ct);
            conn.UpdateRefreshedAccessToken(protectedAccess, refreshed.Value.AccessTokenExpiresAtUtc, timeProvider.GetUtcNow());
            await connectionRepository.SaveChangesDirectAsync(ct);
            return refreshed.Value.AccessToken;
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<DateTimeOffset?> TryGetSpaceReadTimeAsync(
        HttpClient client, string accessToken, string spaceId, CancellationToken ct)
    {
        try
        {
            using var req = CreateAuthorizedRequest(HttpMethod.Get, $"users/me/spaces/{Uri.EscapeDataString(spaceId)}/spaceReadState", accessToken);
            using var resp = await client.SendAsync(req, ct);
            if (!resp.IsSuccessStatusCode) return null;
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
            return GoogleChatApiResponseMapper.ParseOptionalTimestamp(doc.RootElement, "lastReadTime");
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "Could not fetch spaceReadState for {SpaceId}.", spaceId);
            return null;
        }
    }

    private static HttpRequestMessage CreateAuthorizedRequest(HttpMethod method, string relativeUrl, string accessToken)
    {
        var req = new HttpRequestMessage(method, relativeUrl);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return req;
    }
}
