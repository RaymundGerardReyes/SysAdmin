using System.Net.Http.Headers;
using System.Text.Json;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EduQuest.Infrastructure.GoogleChat;

public sealed record ResolvedSpacePresentation(
    string DisplayName,
    string? CounterpartyUserResourceName);

public sealed class GoogleChatMemberNameResolver(
    EduQuestDbContext dbContext,
    ILogger<GoogleChatMemberNameResolver> logger)
{
    public async Task<ResolvedSpacePresentation> ResolveUnnamedSpaceAsync(
        HttpClient client,
        string accessToken,
        string spaceId,
        string spaceName,
        string spaceType,
        string selfGoogleSubject,
        string selfGoogleEmail,
        CancellationToken ct)
    {
        var directory = await LoadDirectoryLookupAsync(ct);
        var members = await FetchSpaceMembersAsync(client, accessToken, spaceId, logger, ct);
        var selfResource = $"users/{selfGoogleSubject}";
        var others = members
            .Where(m => !string.Equals(m.ResourceName, selfResource, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var counterpartyResource = others
            .Select(m => m.ResourceName)
            .FirstOrDefault(EduQuest.Domain.Notifications.Deliveries.EmployeeChatIdentity.IsValidUserResourceName);

        if (directory.ByDmSpaceName.TryGetValue(spaceName, out var mappedDmLabel))
            return new ResolvedSpacePresentation(mappedDmLabel, counterpartyResource);

        if (members.Count == 0)
        {
            var fallback = spaceType == "DIRECT_MESSAGE" ? $"Direct Message ({spaceId})" : spaceId;
            return new ResolvedSpacePresentation(fallback, null);
        }

        if (others.Count == 0)
        {
            var selfLabel = $"{FormatSelfLabel(selfGoogleSubject, selfGoogleEmail, directory)} (You)";
            var validSelf = EduQuest.Domain.Notifications.Deliveries.EmployeeChatIdentity.IsValidUserResourceName(selfResource)
                ? selfResource
                : null;
            return new ResolvedSpacePresentation(selfLabel, validSelf);
        }

        var labels = others
            .Select(m => FormatMemberLabel(m.ResourceName, m.GoogleDisplayName, directory))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(3)
            .ToList();

        var display = labels.Count > 0 ? string.Join(", ", labels) : $"Direct Message ({spaceId})";
        return new ResolvedSpacePresentation(display, counterpartyResource);
    }

    public static async Task<string?> TryDiscoverCounterpartyUserResourceAsync(
        HttpClient client,
        string accessToken,
        string spaceId,
        string selfGoogleSubject,
        ILogger? logger,
        CancellationToken ct)
    {
        var members = await FetchSpaceMembersAsync(client, accessToken, spaceId, logger, ct);
        var selfResource = $"users/{selfGoogleSubject}";
        var counterparty = members
            .Where(m => !string.Equals(m.ResourceName, selfResource, StringComparison.OrdinalIgnoreCase))
            .Select(m => m.ResourceName)
            .FirstOrDefault(EduQuest.Domain.Notifications.Deliveries.EmployeeChatIdentity.IsValidUserResourceName);

        if (!string.IsNullOrWhiteSpace(counterparty))
            return counterparty;

        return members
            .Select(m => m.ResourceName)
            .FirstOrDefault(EduQuest.Domain.Notifications.Deliveries.EmployeeChatIdentity.IsValidUserResourceName);
    }

    public async Task<IReadOnlyDictionary<string, string>> LoadUserLabelsByResourceNameAsync(
        string selfGoogleSubject,
        string selfGoogleEmail,
        CancellationToken ct)
    {
        var directory = await LoadDirectoryLookupAsync(ct);
        var map = new Dictionary<string, string>(directory.ByUserResource, StringComparer.OrdinalIgnoreCase);
        var selfResource = $"users/{selfGoogleSubject}";
        if (!map.ContainsKey(selfResource) && !string.IsNullOrWhiteSpace(selfGoogleEmail))
            map[selfResource] = selfGoogleEmail;
        return map;
    }

    private static async Task<List<(string ResourceName, string? GoogleDisplayName)>> FetchSpaceMembersAsync(
        HttpClient client,
        string accessToken,
        string spaceId,
        ILogger? logger,
        CancellationToken ct)
    {
        var result = new List<(string, string?)>();
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, $"spaces/{Uri.EscapeDataString(spaceId)}/members?pageSize=10");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            using var resp = await client.SendAsync(req, ct);
            if (!resp.IsSuccessStatusCode) return result;

            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
            if (!doc.RootElement.TryGetProperty("memberships", out var arr) || arr.ValueKind != JsonValueKind.Array)
                return result;

            foreach (var membership in arr.EnumerateArray())
            {
                if (!membership.TryGetProperty("member", out var member) || member.ValueKind != JsonValueKind.Object)
                    continue;
                var type = member.TryGetProperty("type", out var t) ? t.GetString() : "HUMAN";
                if (!string.Equals(type, "HUMAN", StringComparison.OrdinalIgnoreCase))
                    continue;

                var name = member.TryGetProperty("name", out var n) ? n.GetString() : null;
                var displayName = member.TryGetProperty("displayName", out var dn) ? dn.GetString() : null;
                if (!string.IsNullOrWhiteSpace(name))
                    result.Add((name, displayName));
            }
        }
        catch (Exception ex)
        {
            logger?.LogDebug(ex, "Could not fetch members for space {SpaceId}.", spaceId);
        }

        return result;
    }

    private async Task<DirectoryLookup> LoadDirectoryLookupAsync(CancellationToken ct)
    {
        var byUserResource = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var byDmSpaceName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        var chatIdentities = await (
            from ci in dbContext.EmployeeChatIdentities.AsNoTracking()
            join e in dbContext.Employees.AsNoTracking() on ci.EmployeeId equals e.Id
            select new
            {
                ci.GoogleChatUserResourceName,
                ci.DirectMessageSpaceName,
                FullName = e.Name.DerivedFullName,
                Email = e.WorkEmail
            }).ToListAsync(ct);

        foreach (var row in chatIdentities)
        {
            var label = CombineNameAndEmail(row.FullName, row.Email.Value);
            if (!string.IsNullOrWhiteSpace(row.GoogleChatUserResourceName))
                byUserResource[row.GoogleChatUserResourceName] = label;
            if (!string.IsNullOrWhiteSpace(row.DirectMessageSpaceName))
                byDmSpaceName[row.DirectMessageSpaceName] = label;
        }

        var externalUsers = await (
            from ext in dbContext.ExternalIdentities.AsNoTracking()
            join u in dbContext.ApplicationUsers.AsNoTracking() on ext.ApplicationUserId equals u.Id
            select new { ext.SubjectId, u.DisplayName, ext.VerifiedEmail })
            .ToListAsync(ct);

        foreach (var row in externalUsers)
        {
            var key = $"users/{row.SubjectId.Value}";
            byUserResource.TryAdd(key, CombineNameAndEmail(row.DisplayName, row.VerifiedEmail));
        }

        var connections = await (
            from c in dbContext.GoogleChatConnections.AsNoTracking()
            join u in dbContext.ApplicationUsers.AsNoTracking() on c.ApplicationUserId equals u.Id
            select new { c.GoogleSubject, u.DisplayName, c.GoogleEmail })
            .ToListAsync(ct);

        foreach (var row in connections)
        {
            var key = $"users/{row.GoogleSubject}";
            byUserResource.TryAdd(key, CombineNameAndEmail(row.DisplayName, row.GoogleEmail));
        }

        return new DirectoryLookup(byUserResource, byDmSpaceName);
    }

    private static string FormatSelfLabel(string selfSubject, string selfEmail, DirectoryLookup lookup) =>
        lookup.ByUserResource.TryGetValue($"users/{selfSubject}", out var known)
            ? known
            : (!string.IsNullOrWhiteSpace(selfEmail) ? selfEmail : "Saved Messages");

    private static string FormatMemberLabel(string resourceName, string? googleDisplayName, DirectoryLookup lookup)
    {
        if (lookup.ByUserResource.TryGetValue(resourceName, out var dbLabel))
        {
            if (!string.IsNullOrWhiteSpace(googleDisplayName) &&
                !dbLabel.Contains(googleDisplayName, StringComparison.OrdinalIgnoreCase) &&
                dbLabel.Contains('@'))
            {
                return $"{googleDisplayName.Trim()} ({dbLabel})";
            }
            return dbLabel;
        }

        if (!string.IsNullOrWhiteSpace(googleDisplayName))
            return googleDisplayName.Trim();

        return resourceName;
    }

    private static string CombineNameAndEmail(string? fullName, string? email)
    {
        var name = fullName?.Trim();
        var mail = email?.Trim().ToLowerInvariant();
        if (!string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(mail))
            return $"{name} ({mail})";
        return !string.IsNullOrWhiteSpace(name) ? name : (mail ?? "Workspace Member");
    }

    private sealed record DirectoryLookup(
        Dictionary<string, string> ByUserResource,
        Dictionary<string, string> ByDmSpaceName);
}
