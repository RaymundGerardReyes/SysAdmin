using System.Text.Json;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.ZohoBigin;

namespace EduQuest.Infrastructure.ZohoBigin;

/// <summary>
/// Executes the 5-step GET-only Zoho Bigin API v2 pre-flight checklist:
/// 1) GET /org  2) GET /users?type=CurrentUser + /settings/profiles
/// 3) GET /settings/fields?module=Tasks|Events|Calls|Notes
/// 4) GET /settings/layouts?module=Pipelines
/// 5) Live probe of GET /Tasks/deleted?type=all and If-Modified-Since on GET /Tasks.
/// </summary>
public sealed class ZohoBiginPreflightVerifier(
    ZohoBiginApiClient apiClient,
    ZohoBiginTokenManager tokenManager,
    TimeProvider timeProvider)
    : IZohoBiginPreflightVerifier
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<Result<ZohoBiginPreflightReportDto>> VerifyActiveConnectionAsync(CancellationToken ct)
    {
        var tok = await tokenManager.GetValidAccessTokenAsync(false, ct);
        if (tok.IsFailure) return tok.Error;
        return await VerifyWithTokenAsync(tok.Value.DataCenter, tok.Value.AccessToken, ct);
    }

    public async Task<Result<ZohoBiginPreflightReportDto>> VerifyWithTokenAsync(
        ZohoBiginDataCenter dataCenter,
        string accessToken,
        CancellationToken ct)
    {
        Task<Result<string>> TokenFn(CancellationToken _) => Task.FromResult(Result.Success(accessToken));
        var checks = new List<ZohoBiginPreflightCheckItemDto>();
        string? orgId = null, orgName = null, licenseEdition = null;
        var orgTimeZone = "Asia/Manila";
        string? userId = null, userEmail = null, profileName = null;
        var isAdmin = false;

        // Step 1: GET /org
        var orgRes = await apiClient.GetRawObjectAsync(dataCenter, "org", TokenFn, null, false, ct);
        if (orgRes.IsSuccess && orgRes.Value.Root.TryGetProperty("org", out var orgArr) && orgArr.ValueKind == JsonValueKind.Array && orgArr.GetArrayLength() > 0)
        {
            var o = orgArr[0];
            orgId = ZohoBiginJsonHelpers.Str(o, "id") ?? ZohoBiginJsonHelpers.Str(o, "zgid");
            orgName = ZohoBiginJsonHelpers.Str(o, "company_name") ?? ZohoBiginJsonHelpers.Str(o, "alias");
            orgTimeZone = ZohoBiginJsonHelpers.Str(o, "time_zone") ?? "Asia/Manila";
            if (o.TryGetProperty("license_details", out var ld) && ld.ValueKind == JsonValueKind.Object)
                licenseEdition = ZohoBiginJsonHelpers.Str(ld, "paid_type") ?? (ld.TryGetProperty("paid", out var p) && p.ValueKind == JsonValueKind.True ? "Paid" : "Free");
            checks.Add(new(1, "Organization & Regional DC (/org)", true, false, $"Connected to {orgName ?? "Bigin Org"} ({dataCenter}, TZ: {orgTimeZone}, Edition: {licenseEdition ?? "Unknown"})."));
        }
        else
        {
            checks.Add(new(1, "Organization & Regional DC (/org)", false, false, orgRes.IsFailure ? orgRes.Error.Message : "Empty /org payload."));
        }

        // Step 2: GET /users?type=CurrentUser
        var usrRes = await apiClient.GetRawObjectAsync(dataCenter, "users?type=CurrentUser", TokenFn, null, false, ct);
        if (usrRes.IsSuccess && usrRes.Value.Root.TryGetProperty("users", out var usrArr) && usrArr.ValueKind == JsonValueKind.Array && usrArr.GetArrayLength() > 0)
        {
            var u = usrArr[0];
            userId = ZohoBiginJsonHelpers.Str(u, "id");
            userEmail = ZohoBiginJsonHelpers.Str(u, "email");
            (_, profileName, _) = ZohoBiginJsonHelpers.Lookup(u, "profile");
            isAdmin = !string.IsNullOrWhiteSpace(profileName) && profileName.Contains("Admin", StringComparison.OrdinalIgnoreCase);
            checks.Add(new(2, "Administrator Role Hierarchy (/users?type=CurrentUser)", true, !isAdmin,
                isAdmin ? $"Verified Administrator profile ({profileName}) for {userEmail}."
                    : $"WARNING: Connected user ({userEmail}) has profile '{profileName ?? "Unknown"}'. Non-admin tokens silently omit other reps' activities."));
        }
        else
        {
            checks.Add(new(2, "Administrator Role Hierarchy (/users?type=CurrentUser)", false, true, usrRes.IsFailure ? usrRes.Error.Message : "Unable to read CurrentUser."));
        }

        // Step 3: GET /settings/fields?module=Tasks|Events|Calls|Notes
        var tasksFields = await DiscoverFieldNamesAsync(dataCenter, "Tasks", TokenFn, ct);
        var eventsFields = await DiscoverFieldNamesAsync(dataCenter, "Events", TokenFn, ct);
        var callsFields = await DiscoverFieldNamesAsync(dataCenter, "Calls", TokenFn, ct);
        var notesFields = await DiscoverFieldNamesAsync(dataCenter, "Notes", TokenFn, ct);
        var callsLegacy = callsFields.Contains("Who_Id", StringComparer.OrdinalIgnoreCase) && !callsFields.Contains("Contact_Name", StringComparer.OrdinalIgnoreCase);
        checks.Add(new(3, "Live Module Field Discovery (/settings/fields)", tasksFields.Count > 0 && callsFields.Count > 0, false,
            $"Tasks: {tasksFields.Count} fields, Events: {eventsFields.Count}, Calls: {callsFields.Count} ({(callsLegacy ? "Legacy Who_Id/What_Id" : "v2 Contact_Name/Related_To")}), Notes: {(notesFields.Count > 0 ? "Available" : "Skipped")}."));

        // Step 4: GET /settings/layouts?module=Pipelines
        var layoutsRes = await apiClient.GetRawObjectAsync(dataCenter, "settings/layouts?module=Pipelines", TokenFn, null, false, ct);
        var pipelineNames = new List<string>();
        if (layoutsRes.IsSuccess && layoutsRes.Value.Root.TryGetProperty("layouts", out var layArr) && layArr.ValueKind == JsonValueKind.Array)
        {
            foreach (var l in layArr.EnumerateArray())
            {
                var n = ZohoBiginJsonHelpers.Str(l, "name");
                if (!string.IsNullOrWhiteSpace(n)) pipelineNames.Add(n);
            }
            checks.Add(new(4, "Team Pipelines & Layouts (/settings/layouts?module=Pipelines)", true, false, $"Discovered {pipelineNames.Count} Team Pipeline layout(s)."));
        }
        else
        {
            checks.Add(new(4, "Team Pipelines & Layouts (/settings/layouts?module=Pipelines)", false, true, layoutsRes.IsFailure ? layoutsRes.Error.Message : "No layouts returned."));
        }

        // Step 5: Live /Tasks/deleted?type=all and If-Modified-Since probe
        var delRes = await apiClient.GetPageAsync(dataCenter, "Tasks/deleted?type=all&page=1&per_page=1", TokenFn, null, null, false, ct);
        var imsRes = await apiClient.GetPageAsync(dataCenter, "Tasks?fields=Subject,Modified_Time&page=1&per_page=1", TokenFn, null, timeProvider.GetUtcNow().AddMinutes(5), false, ct);
        var supportsIms = imsRes.IsSuccess && (imsRes.Value.NotModified || imsRes.Value.Records.Count == 0);
        checks.Add(new(5, "Deleted Ledger & If-Modified-Since Probe", delRes.IsSuccess, !supportsIms,
            delRes.IsSuccess
                ? $"GET /Tasks/deleted?type=all OK; If-Modified-Since {(supportsIms ? "supported (304/empty)" : "fallback to sort_by=Modified_Time watermark")}."
                : $"Deleted probe failed: {delRes.Error.Message}"));

        var schema = new ZohoBiginDiscoveredSchema(
            CallsUsesLegacyKeys: callsLegacy,
            TasksFields: tasksFields,
            EventsFields: eventsFields,
            CallsFields: callsFields,
            NotesAvailable: notesFields.Count > 0,
            TeamPipelineNames: pipelineNames);

        return new ZohoBiginPreflightReportDto(
            Passed: checks.All(c => c.Passed),
            IsAdminProfile: isAdmin,
            OrgId: orgId,
            OrgName: orgName,
            OrgTimeZone: orgTimeZone,
            LicenseEdition: licenseEdition,
            ConnectedZohoUserId: userId,
            ConnectedZohoEmail: userEmail,
            ConnectedProfileName: profileName,
            SupportsIfModifiedSince: supportsIms,
            CallsUsesLegacyWhoWhatKeys: callsLegacy,
            TeamPipelineCount: pipelineNames.Count,
            Checks: checks,
            VerifiedAtUtc: timeProvider.GetUtcNow(),
            DiscoveredSchemaJson: JsonSerializer.Serialize(schema, JsonOptions));
    }

    private async Task<List<string>> DiscoverFieldNamesAsync(
        ZohoBiginDataCenter dc,
        string module,
        Func<CancellationToken, Task<Result<string>>> tokenFn,
        CancellationToken ct)
    {
        var res = await apiClient.GetRawObjectAsync(dc, $"settings/fields?module={module}", tokenFn, null, false, ct);
        var names = new List<string>();
        if (res.IsSuccess && res.Value.Root.TryGetProperty("fields", out var arr) && arr.ValueKind == JsonValueKind.Array)
        {
            foreach (var f in arr.EnumerateArray())
            {
                var apiName = ZohoBiginJsonHelpers.Str(f, "api_name");
                if (!string.IsNullOrWhiteSpace(apiName)) names.Add(apiName);
            }
        }
        return names;
    }
}
