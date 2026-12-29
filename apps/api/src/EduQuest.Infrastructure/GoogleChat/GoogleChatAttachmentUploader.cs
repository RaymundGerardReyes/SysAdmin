using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using EduQuest.Domain.Common;
using EduQuest.Domain.Notifications.Deliveries;
using EduQuest.Infrastructure.Observability;
using Microsoft.Extensions.Logging;

namespace EduQuest.Infrastructure.GoogleChat;

public sealed record GoogleChatUploadedAttachment(
    string? ResourceName,
    string? AttachmentUploadToken,
    JsonElement RawAttachmentDataRef);

public sealed record GoogleChatSpaceMemberAuditDto(
    string SpaceId,
    int TotalHumanMembers,
    IReadOnlyList<string> MatchedMembers,
    IReadOnlyList<string> UnlistedMembers);

/// <summary>
/// Uploads binary .xlsx / .csv / .pdf attachments via Google Chat REST API v1 multipart/related
/// media upload and creates messages referencing returned attachmentDataRef tokens.
/// </summary>
public sealed class GoogleChatAttachmentUploader(
    IHttpClientFactory httpClientFactory,
    GoogleChatUserTokenService tokenService,
    GoogleChatMemberNameResolver memberNameResolver,
    ILogger<GoogleChatAttachmentUploader> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<Result<GoogleChatUploadedAttachment>> UploadAttachmentAsync(
        string accessToken,
        string spaceName,
        string fileName,
        string contentType,
        byte[] fileBytes,
        CancellationToken ct)
    {
        var normalizedSpace = NormalizeSpaceName(spaceName);
        var boundary = $"eq_crm_{Guid.NewGuid():N}";
        using var multipart = new MultipartContent("related", boundary);

        var metadataJson = JsonSerializer.Serialize(new { filename = fileName }, JsonOptions);
        var metaPart = new StringContent(metadataJson, Encoding.UTF8, "application/json");
        multipart.Add(metaPart);

        var filePart = new ByteArrayContent(fileBytes);
        filePart.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
        multipart.Add(filePart);

        using var client = httpClientFactory.CreateClient("GoogleChatUploadApi");
        using var req = new HttpRequestMessage(HttpMethod.Post, $"{normalizedSpace}/attachments:upload?uploadType=multipart");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        req.Content = multipart;

        using var resp = await client.SendAsync(req, ct);
        var body = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode)
        {
            logger.LogWarning(
                "Google Chat attachments:upload failed (Status={StatusCode}, Project={Project}, Space={Space}, File={FileName}): {Body}",
                (int)resp.StatusCode, tokenService.ActiveGcpProjectNumber ?? "unknown", SensitiveLogMasker.MaskToken(normalizedSpace), fileName, body.Length > 300 ? body[..300] : body);
            return GoogleChatApiResponseMapper.MapApiFailure(
                resp.StatusCode, "GCHAT_ATTACHMENT_UPLOAD_FAILED", "Failed to upload file attachment to Google Chat.", body, tokenService.ActiveGcpProjectNumber);
        }

        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        var dataRef = root.TryGetProperty("attachmentDataRef", out var adr) ? adr.Clone() : root.Clone();
        var resourceName = dataRef.TryGetProperty("resourceName", out var rn) ? rn.GetString() : null;
        var uploadToken = dataRef.TryGetProperty("attachmentUploadToken", out var ut) ? ut.GetString() : null;
        return new GoogleChatUploadedAttachment(resourceName, uploadToken, dataRef);
    }

    public async Task<Result<string>> SendMessageWithAttachmentsAsync(
        string accessToken,
        string spaceName,
        string text,
        IReadOnlyList<GoogleChatUploadedAttachment> attachments,
        Guid requestId,
        CancellationToken ct)
    {
        var normalizedSpace = NormalizeSpaceName(spaceName);
        var url = $"{normalizedSpace}/messages?requestId={Uri.EscapeDataString(requestId.ToString("D"))}";

        object payload = attachments.Count == 0
            ? new { text }
            : new
            {
                text,
                attachment = attachments.Select(a => new { attachmentDataRef = a.RawAttachmentDataRef }).ToArray()
            };

        using var client = httpClientFactory.CreateClient("GoogleChatUserApi");
        using var req = new HttpRequestMessage(HttpMethod.Post, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        req.Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json");

        using var resp = await client.SendAsync(req, ct);
        var body = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode)
        {
            logger.LogWarning(
                "Google Chat spaces.messages.create with attachments failed (Status={StatusCode}, Project={Project}, Space={Space}): {Body}",
                (int)resp.StatusCode, tokenService.ActiveGcpProjectNumber ?? "unknown", SensitiveLogMasker.MaskToken(normalizedSpace), body.Length > 300 ? body[..300] : body);
            return GoogleChatApiResponseMapper.MapApiFailure(
                resp.StatusCode, "GCHAT_SEND_REPORT_FAILED", "Failed to post report message to Google Chat.", body, tokenService.ActiveGcpProjectNumber);
        }

        using var doc = JsonDocument.Parse(body);
        return doc.RootElement.TryGetProperty("name", out var nameProp) ? nameProp.GetString() ?? normalizedSpace : normalizedSpace;
    }

    public async Task<Result<string>> ResolveOrCreateDirectMessageSpaceAsync(
        string accessToken,
        string recipientEmail,
        string? knownDmSpaceName,
        CancellationToken ct)
    {
        if (EmployeeChatIdentity.IsValidSpaceName(knownDmSpaceName))
            return knownDmSpaceName!.Trim();

        var targetUser = $"users/{recipientEmail.Trim().ToLowerInvariant()}";
        using var client = httpClientFactory.CreateClient("GoogleChatUserApi");

        using (var findReq = new HttpRequestMessage(HttpMethod.Get, $"spaces:findDirectMessage?name={Uri.EscapeDataString(targetUser)}"))
        {
            findReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            using var findResp = await client.SendAsync(findReq, ct);
            if (findResp.IsSuccessStatusCode)
            {
                var found = await findResp.Content.ReadFromJsonAsync<SpaceNameDto>(JsonOptions, ct);
                if (EmployeeChatIdentity.IsValidSpaceName(found?.Name)) return found!.Name!.Trim();
            }
            else if (findResp.StatusCode != HttpStatusCode.NotFound)
            {
                var body = await findResp.Content.ReadAsStringAsync(ct);
                return GoogleChatApiResponseMapper.MapApiFailure(
                    findResp.StatusCode, "GCHAT_DM_LOOKUP_FAILED", $"Failed locating DM for {recipientEmail}.", body);
            }
        }

        using var setupReq = new HttpRequestMessage(HttpMethod.Post, "spaces:setup");
        setupReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        setupReq.Content = JsonContent.Create(new
        {
            space = new { spaceType = "DIRECT_MESSAGE" },
            memberships = new[] { new { member = new { name = targetUser, type = "HUMAN" } } }
        }, options: JsonOptions);

        using var setupResp = await client.SendAsync(setupReq, ct);
        if (setupResp.IsSuccessStatusCode)
        {
            var created = await setupResp.Content.ReadFromJsonAsync<SpaceNameDto>(JsonOptions, ct);
            if (EmployeeChatIdentity.IsValidSpaceName(created?.Name)) return created!.Name!.Trim();
        }

        return Error.NotFound(
            "CHAT_DM_NOT_INITIALIZED",
            $"Could not find or create a Google Chat DM with '{recipientEmail}'. Start a direct chat with them once in Google Chat and retry.");
    }

    public async Task<Result<GoogleChatSpaceMemberAuditDto>> AuditSpaceMembersAgainstAllowlistAsync(
        Guid actorUserId,
        string spaceId,
        IReadOnlyCollection<string> allowlistedEmails,
        CancellationToken ct)
    {
        var tokenRes = await tokenService.GetValidAccessTokenAsync(actorUserId, ct);
        if (tokenRes.IsFailure) return tokenRes.Error;

        var auth = tokenRes.Value;
        var cleanSpaceId = spaceId.StartsWith("spaces/", StringComparison.OrdinalIgnoreCase)
            ? spaceId["spaces/".Length..]
            : spaceId.Trim();

        using var client = httpClientFactory.CreateClient("GoogleChatUserApi");
        using var req = new HttpRequestMessage(HttpMethod.Get, $"spaces/{Uri.EscapeDataString(cleanSpaceId)}/members?pageSize=100");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        using var resp = await client.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode)
        {
            var body = await resp.Content.ReadAsStringAsync(ct);
            return GoogleChatApiResponseMapper.MapApiFailure(
                resp.StatusCode, "GCHAT_SPACE_MEMBERS_FAILED", "Could not inspect Google Chat space members.", body);
        }

        var directoryLabels = await memberNameResolver.LoadUserLabelsByResourceNameAsync(auth.GoogleSubject, auth.GoogleEmail, ct);
        var allowSet = new HashSet<string>(
            allowlistedEmails.Select(e => e.Trim().ToLowerInvariant()).Where(e => e.Length > 0),
            StringComparer.OrdinalIgnoreCase);
        allowSet.Add(auth.GoogleEmail.Trim().ToLowerInvariant());

        var matched = new List<string>();
        var unlisted = new List<string>();
        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        if (doc.RootElement.TryGetProperty("memberships", out var arr) && arr.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in arr.EnumerateArray())
            {
                if (!item.TryGetProperty("member", out var member)) continue;
                var type = member.TryGetProperty("type", out var t) ? t.GetString() : "HUMAN";
                if (!string.Equals(type, "HUMAN", StringComparison.OrdinalIgnoreCase)) continue;

                var resource = member.TryGetProperty("name", out var n) ? n.GetString() ?? string.Empty : string.Empty;
                var display = member.TryGetProperty("displayName", out var dn) ? dn.GetString() : null;
                var label = directoryLabels.TryGetValue(resource, out var known) ? known : (display ?? resource);

                var isAllowed = allowSet.Any(email => label.Contains(email, StringComparison.OrdinalIgnoreCase));
                if (isAllowed) matched.Add(label);
                else unlisted.Add(label);
            }
        }

        return new GoogleChatSpaceMemberAuditDto(cleanSpaceId, matched.Count + unlisted.Count, matched, unlisted);
    }

    private static string NormalizeSpaceName(string raw) =>
        raw.Trim().StartsWith("spaces/", StringComparison.OrdinalIgnoreCase)
            ? raw.Trim()
            : $"spaces/{raw.Trim()}";

    private sealed record SpaceNameDto(string? Name);
}
