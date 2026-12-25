using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Application.Abstractions.Notifications;
using EduQuest.Domain.Common;

namespace EduQuest.Infrastructure.GoogleChat;

internal sealed record GoogleApiErrorInfo(string? Message, string? Status, string? Reason);

internal static class GoogleChatApiResponseMapper
{
    public static GoogleChatMessageDto ParseMessage(JsonElement item)
    {
        var msgName = item.TryGetProperty("name", out var n) ? n.GetString() ?? string.Empty : string.Empty;
        var text = item.TryGetProperty("text", out var t) ? t.GetString() ?? string.Empty : string.Empty;
        var senderName = string.Empty;
        var senderDisplay = "Workspace Member";
        if (item.TryGetProperty("sender", out var sender) && sender.ValueKind == JsonValueKind.Object)
        {
            senderName = sender.TryGetProperty("name", out var sn) ? sn.GetString() ?? string.Empty : string.Empty;
            var dn = sender.TryGetProperty("displayName", out var sdn) ? sdn.GetString() : null;
            if (!string.IsNullOrWhiteSpace(dn)) senderDisplay = dn;
        }

        var threadName = item.TryGetProperty("thread", out var th) && th.ValueKind == JsonValueKind.Object && th.TryGetProperty("name", out var tn)
            ? tn.GetString()
            : null;
        var created = ParseOptionalTimestamp(item, "createTime") ?? DateTimeOffset.UtcNow;
        return new GoogleChatMessageDto(msgName, senderName, senderDisplay, text, created, threadName);
    }

    public static DateTimeOffset? ParseOptionalTimestamp(JsonElement el, string prop) =>
        el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String && DateTimeOffset.TryParse(v.GetString(), out var dt)
            ? dt
            : null;

    public static Error MapApiFailure(HttpStatusCode status, string code, string message, string? responseBody = null)
    {
        var parsed = ParseGoogleError(responseBody);
        var googleDetail = parsed.Message;
        var statusSuffix = !string.IsNullOrWhiteSpace(parsed.Status) ? $" [{parsed.Status}]" : string.Empty;

        if (status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            return Error.Unauthorized(
                "GCHAT_REAUTH_REQUIRED",
                string.IsNullOrWhiteSpace(googleDetail)
                    ? "Google Chat authorization expired or lacks required scopes. Please reconnect."
                    : $"Google Chat permission error{statusSuffix}: {googleDetail}");
        }

        if (status == HttpStatusCode.NotFound)
        {
            return Error.PreconditionFailed(
                code,
                string.IsNullOrWhiteSpace(googleDetail)
                    ? $"{message} (HTTP 404). Verify Google Chat API App Configuration is saved in Google Cloud Console."
                    : $"{message}{statusSuffix}: {googleDetail}");
        }

        if (status == HttpStatusCode.BadRequest)
        {
            return Error.Validation(
                code,
                string.IsNullOrWhiteSpace(googleDetail) ? $"{message} (HTTP 400)." : $"{message}{statusSuffix}: {googleDetail}");
        }

        return Error.Unexpected(
            code,
            string.IsNullOrWhiteSpace(googleDetail) ? $"{message} (HTTP {(int)status})." : $"{message}{statusSuffix}: {googleDetail}");
    }

    public static string? TryExtractGoogleErrorMessage(string? body) => ParseGoogleError(body).Message;

    public static GoogleApiErrorInfo ParseGoogleError(string? body)
    {
        if (string.IsNullOrWhiteSpace(body)) return new GoogleApiErrorInfo(null, null, null);
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("error", out var err) || err.ValueKind != JsonValueKind.Object)
                return new GoogleApiErrorInfo(null, null, null);

            var msg = err.TryGetProperty("message", out var m) ? m.GetString() : null;
            var status = err.TryGetProperty("status", out var s) ? s.GetString() : null;
            string? reason = null;

            if (err.TryGetProperty("details", out var details) && details.ValueKind == JsonValueKind.Array)
            {
                foreach (var d in details.EnumerateArray())
                {
                    if (d.ValueKind == JsonValueKind.Object && d.TryGetProperty("reason", out var r))
                    {
                        reason = r.GetString();
                        if (!string.IsNullOrWhiteSpace(reason)) break;
                    }
                }
            }

            return new GoogleApiErrorInfo(msg, status, reason);
        }
        catch
        {
            return new GoogleApiErrorInfo(null, null, null);
        }
    }

    public static Guid? DeriveDeterministicRequestId(Guid applicationUserId, string spaceId, string? idempotencyKey)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey)) return null;
        if (Guid.TryParse(idempotencyKey.Trim(), out var explicitGuid) && explicitGuid != Guid.Empty)
            return explicitGuid;

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"gchat-inbox:{applicationUserId:N}:{spaceId.Trim()}:{idempotencyKey.Trim()}"));
        Span<byte> guidBytes = stackalloc byte[16];
        hash.AsSpan(0, 16).CopyTo(guidBytes);
        guidBytes[6] = (byte)((guidBytes[6] & 0x0F) | 0x50);
        guidBytes[8] = (byte)((guidBytes[8] & 0x3F) | 0x80);
        return new Guid(guidBytes);
    }

    public static GoogleChatSendResult MapUserOutboxSendFailure(
        HttpStatusCode status, string? spaceName, string? body, out GoogleApiErrorInfo parsed)
    {
        parsed = ParseGoogleError(body);
        var detail = parsed.Message;

        if (status == HttpStatusCode.NotFound &&
            !string.IsNullOrWhiteSpace(detail) &&
            detail.Contains("Google Chat app not found", StringComparison.OrdinalIgnoreCase))
        {
            return new GoogleChatSendResult(
                GoogleChatDeliveryOutcome.NotConfigured, false, spaceName, null,
                "GOOGLE_CHAT_APP_NOT_CONFIGURED", detail);
        }

        if (status == HttpStatusCode.TooManyRequests)
        {
            return new GoogleChatSendResult(
                GoogleChatDeliveryOutcome.RateLimited, true, spaceName, null,
                "GOOGLE_CHAT_RATE_LIMITED", detail ?? "Google Chat API rate limit exceeded; retry scheduled.");
        }

        if ((int)status >= 500)
        {
            return new GoogleChatSendResult(
                GoogleChatDeliveryOutcome.TransientFailure, true, spaceName, null,
                $"GOOGLE_CHAT_HTTP_{(int)status}", detail ?? $"Transient Google Chat API error ({(int)status}).");
        }

        if (status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            return new GoogleChatSendResult(
                GoogleChatDeliveryOutcome.Forbidden, false, spaceName, null,
                "GOOGLE_CHAT_FORBIDDEN", detail ?? "Google Chat rejected the sender credentials or permissions.");
        }

        return new GoogleChatSendResult(
            GoogleChatDeliveryOutcome.DirectMessageNotInitialized, false, spaceName, null,
            $"GOOGLE_CHAT_HTTP_{(int)status}", detail ?? $"Google Chat rejected message delivery (HTTP {(int)status}).");
    }

    public static async Task<DateTimeOffset?> TryGetSpaceReadTimeAsync(
        HttpClient client, string accessToken, string spaceId, CancellationToken ct)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, $"users/me/spaces/{Uri.EscapeDataString(spaceId)}/spaceReadState");
            req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
            using var resp = await client.SendAsync(req, ct);
            if (!resp.IsSuccessStatusCode) return null;
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
            return ParseOptionalTimestamp(doc.RootElement, "lastReadTime");
        }
        catch { return null; }
    }
}
