using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.ZohoBigin;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.ZohoBigin;

public sealed record ZohoBiginPageResult(
    IReadOnlyList<JsonElement> Records,
    bool MoreRecords,
    string? NextPageToken,
    bool NotModified,
    int ApiCallsUsed);

/// <summary>
/// Strictly HTTP GET-only Zoho Bigin API v2 client.
/// Handles 200/204/304/401/403/429/500, page -> page_token cursoring past 2,000 rows,
/// Authorization: Zoho-oauthtoken header, and concurrency capping below edition limits.
/// </summary>
public sealed class ZohoBiginApiClient(
    IHttpClientFactory httpClientFactory,
    IOptions<ZohoBiginOptions> options)
{
    public const string ApiHttpClientName = "ZohoBiginApi";

    private readonly ZohoBiginOptions _options = options.Value;
    private readonly SemaphoreSlim _freeLimiter = new(Math.Max(1, options.Value.MaxConcurrentRequestsFree));
    private readonly SemaphoreSlim _paidLimiter = new(Math.Max(1, options.Value.MaxConcurrentRequestsPaid));

    public async Task<Result<ZohoBiginPageResult>> GetPageAsync(
        ZohoBiginDataCenter dataCenter,
        string relativePathAndQuery,
        Func<CancellationToken, Task<Result<string>>> getAccessTokenAsync,
        Func<CancellationToken, Task<Result<string>>>? forceRefreshTokenAsync,
        DateTimeOffset? ifModifiedSinceUtc,
        bool isPaidEdition,
        CancellationToken ct)
    {
        var tokenRes = await getAccessTokenAsync(ct);
        if (tokenRes.IsFailure) return tokenRes.Error;
        var fullUrl = $"{ZohoBiginRegionEndpoints.Resolve(dataCenter).ApiBaseUrl.TrimEnd('/')}/{relativePathAndQuery.TrimStart('/')}";
        var limiter = isPaidEdition ? _paidLimiter : _freeLimiter;
        var token = tokenRes.Value;
        var refreshedOnce = false;
        var calls = 0;

        for (var attempt = 0; attempt < 4; attempt++)
        {
            await limiter.WaitAsync(ct);
            HttpResponseMessage resp;
            string body;
            try
            {
                calls++;
                using var req = new HttpRequestMessage(HttpMethod.Get, fullUrl);
                req.Headers.TryAddWithoutValidation("Authorization", $"Zoho-oauthtoken {token}");
                req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                if (ifModifiedSinceUtc.HasValue)
                    req.Headers.TryAddWithoutValidation("If-Modified-Since", ifModifiedSinceUtc.Value.ToString("yyyy-MM-ddTHH:mm:sszzz"));
                resp = await httpClientFactory.CreateClient(ApiHttpClientName).SendAsync(req, ct);
                body = resp.StatusCode is HttpStatusCode.NoContent or HttpStatusCode.NotModified ? string.Empty : await resp.Content.ReadAsStringAsync(ct);
            }
            finally { limiter.Release(); }

            using (resp)
            {
                if (resp.StatusCode == HttpStatusCode.NoContent) return new ZohoBiginPageResult([], false, null, false, calls);
                if (resp.StatusCode == HttpStatusCode.NotModified) return new ZohoBiginPageResult([], false, null, true, calls);
                if (resp.IsSuccessStatusCode) return ParseSuccessPage(body, calls);

                if (resp.StatusCode == HttpStatusCode.Unauthorized && !refreshedOnce && forceRefreshTokenAsync is not null)
                {
                    var (errCode, _) = ExtractZohoError(body);
                    if (string.Equals(errCode, "OAUTH_SCOPE_MISMATCH", StringComparison.OrdinalIgnoreCase))
                        return Error.Forbidden("ZBIGIN_OAUTH_SCOPE_MISMATCH", "Zoho Bigin token lacks required .READ scopes. Re-authorize the integration.");
                    refreshedOnce = true;
                    var refreshed = await forceRefreshTokenAsync(ct);
                    if (refreshed.IsFailure) return refreshed.Error;
                    token = refreshed.Value;
                    continue;
                }

                if (resp.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.InternalServerError or HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable && attempt < 3)
                {
                    await Task.Delay((int)(400 * Math.Pow(2, attempt)) + Random.Shared.Next(50, 250), ct);
                    continue;
                }

                var (code, message) = ExtractZohoError(body);
                return resp.StatusCode switch
                {
                    HttpStatusCode.Unauthorized => Error.Unauthorized($"ZBIGIN_{code}", message),
                    HttpStatusCode.Forbidden => Error.Forbidden($"ZBIGIN_{code}", message),
                    HttpStatusCode.NotFound => Error.NotFound($"ZBIGIN_{code}", message),
                    _ => Error.Validation($"ZBIGIN_{code}", $"Bigin GET failed ({(int)resp.StatusCode}): {message}")
                };
            }
        }
        return Error.Conflict("ZBIGIN_RETRY_EXHAUSTED", "Zoho Bigin API request failed after bounded retries.");
    }

    public async Task<Result<(List<JsonElement> Records, int ApiCallsUsed, bool NotModified)>> FetchAllPagesAsync(
        ZohoBiginDataCenter dataCenter,
        string baseEndpointPath,
        string? baseQueryParams,
        Func<CancellationToken, Task<Result<string>>> getAccessTokenAsync,
        Func<CancellationToken, Task<Result<string>>>? forceRefreshTokenAsync,
        DateTimeOffset? ifModifiedSinceUtc,
        bool isPaidEdition,
        Func<JsonElement, bool>? shouldStopAtRecord,
        int maxPages,
        CancellationToken ct)
    {
        var all = new List<JsonElement>();
        var totalCalls = 0;
        var page = 1;
        string? pageToken = null;

        for (var i = 0; i < Math.Max(1, maxPages); i++)
        {
            var sep = string.IsNullOrWhiteSpace(baseQueryParams) ? "?" : $"?{baseQueryParams}&";
            var cursor = !string.IsNullOrWhiteSpace(pageToken)
                ? $"page_token={Uri.EscapeDataString(pageToken)}&per_page=200"
                : $"page={page}&per_page=200";
            var path = $"{baseEndpointPath.TrimStart('/')}{sep}{cursor}";

            var pageRes = await GetPageAsync(
                dataCenter, path, getAccessTokenAsync, forceRefreshTokenAsync,
                i == 0 ? ifModifiedSinceUtc : null, isPaidEdition, ct);

            if (pageRes.IsFailure) return pageRes.Error;
            totalCalls += pageRes.Value.ApiCallsUsed;

            if (pageRes.Value.NotModified)
                return (all, totalCalls, true);

            var stoppedEarly = false;
            foreach (var rec in pageRes.Value.Records)
            {
                if (shouldStopAtRecord is not null && shouldStopAtRecord(rec))
                {
                    stoppedEarly = true;
                    break;
                }
                all.Add(rec);
            }

            if (stoppedEarly || !pageRes.Value.MoreRecords) break;
            if (!string.IsNullOrWhiteSpace(pageRes.Value.NextPageToken)) pageToken = pageRes.Value.NextPageToken;
            else if (page < 10) page++;
            else break;
        }

        return (all, totalCalls, false);
    }

    public async Task<Result<(JsonElement Root, int ApiCallsUsed)>> GetRawObjectAsync(
        ZohoBiginDataCenter dataCenter,
        string relativePathAndQuery,
        Func<CancellationToken, Task<Result<string>>> getAccessTokenAsync,
        Func<CancellationToken, Task<Result<string>>>? forceRefreshTokenAsync,
        bool isPaidEdition,
        CancellationToken ct)
    {
        var tokenRes = await getAccessTokenAsync(ct);
        if (tokenRes.IsFailure) return tokenRes.Error;
        var fullUrl = $"{ZohoBiginRegionEndpoints.Resolve(dataCenter).ApiBaseUrl.TrimEnd('/')}/{relativePathAndQuery.TrimStart('/')}";
        var limiter = isPaidEdition ? _paidLimiter : _freeLimiter;
        var token = tokenRes.Value;

        for (var attempt = 0; attempt < 2; attempt++)
        {
            await limiter.WaitAsync(ct);
            HttpResponseMessage resp;
            string body;
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, fullUrl);
                req.Headers.TryAddWithoutValidation("Authorization", $"Zoho-oauthtoken {token}");
                req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                resp = await httpClientFactory.CreateClient(ApiHttpClientName).SendAsync(req, ct);
                body = resp.StatusCode == HttpStatusCode.NoContent ? "{}" : await resp.Content.ReadAsStringAsync(ct);
            }
            finally { limiter.Release(); }

            using (resp)
            {
                if (resp.StatusCode == HttpStatusCode.Unauthorized && attempt == 0 && forceRefreshTokenAsync is not null)
                {
                    var refreshed = await forceRefreshTokenAsync(ct);
                    if (refreshed.IsFailure) return refreshed.Error;
                    token = refreshed.Value;
                    continue;
                }
                if (!resp.IsSuccessStatusCode)
                {
                    var (code, message) = ExtractZohoError(body);
                    return Error.Validation($"ZBIGIN_{code}", message);
                }
                using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(body) ? "{}" : body);
                return (doc.RootElement.Clone(), attempt + 1);
            }
        }
        return Error.Unauthorized("ZBIGIN_UNAUTHORIZED", "Zoho Bigin request failed authorization.");
    }

    private static Result<ZohoBiginPageResult> ParseSuccessPage(string body, int calls)
    {
        if (string.IsNullOrWhiteSpace(body)) return new ZohoBiginPageResult([], false, null, false, calls);
        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        var list = new List<JsonElement>();
        if (root.TryGetProperty("data", out var dataEl) && dataEl.ValueKind == JsonValueKind.Array)
            foreach (var item in dataEl.EnumerateArray()) list.Add(item.Clone());
        else if (root.TryGetProperty("users", out var usersEl) && usersEl.ValueKind == JsonValueKind.Array)
            foreach (var item in usersEl.EnumerateArray()) list.Add(item.Clone());

        var more = false;
        string? nextToken = null;
        if (root.TryGetProperty("info", out var infoEl) && infoEl.ValueKind == JsonValueKind.Object)
        {
            more = infoEl.TryGetProperty("more_records", out var m) && m.ValueKind == JsonValueKind.True;
            if (infoEl.TryGetProperty("next_page_token", out var nt) && nt.ValueKind == JsonValueKind.String)
                nextToken = nt.GetString();
        }
        return new ZohoBiginPageResult(list, more, nextToken, false, calls);
    }

    private static (string Code, string Message) ExtractZohoError(string body)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(body))
            {
                using var doc = JsonDocument.Parse(body);
                var r = doc.RootElement;
                var code = r.TryGetProperty("code", out var c) ? c.GetString() : null;
                var msg = r.TryGetProperty("message", out var m) ? m.GetString() : null;
                if (!string.IsNullOrWhiteSpace(code) || !string.IsNullOrWhiteSpace(msg))
                    return (code ?? "API_ERROR", msg ?? "Zoho Bigin returned an error.");
            }
        }
        catch { /* non-JSON body */ }
        return ("API_ERROR", string.IsNullOrWhiteSpace(body) ? "Zoho Bigin returned an error." : body[..Math.Min(body.Length, 240)]);
    }
}
