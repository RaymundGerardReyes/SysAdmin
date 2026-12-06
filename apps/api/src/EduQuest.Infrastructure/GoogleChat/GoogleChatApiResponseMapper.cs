using System.Net;
using System.Text.Json;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Domain.Common;

namespace EduQuest.Infrastructure.GoogleChat;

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

    public static Error MapApiFailure(HttpStatusCode status, string code, string message) =>
        status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
            ? Error.Unauthorized("GCHAT_REAUTH_REQUIRED", "Google Chat authorization expired or lacks required scopes. Please reconnect.")
            : Error.Unexpected(code, $"{message} (HTTP {(int)status}).");
}
