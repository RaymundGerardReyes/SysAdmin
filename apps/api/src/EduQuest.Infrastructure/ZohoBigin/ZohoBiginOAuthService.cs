using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.Users;
using EduQuest.Domain.Integrations.ZohoBigin;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.ZohoBigin;

/// <summary>
/// Manages Zoho OAuth 2.0 consent URLs, authorization/Self-Client code exchange, and 1-hour token refresh.
/// Enforces a rolling <= 4 refreshes/min guard so Zoho's 5 req/min 10-minute access_denied block is never tripped.
/// </summary>
public sealed class ZohoBiginOAuthService(
    IHttpClientFactory httpClientFactory,
    ISecretVaultResolver secretVaultResolver,
    IOptions<ZohoBiginOptions> options,
    TimeProvider timeProvider)
    : IZohoBiginOAuthService
{
    public const string OAuthHttpClientName = "ZohoBiginOAuth";
    private const int MaxRefreshesPerMinute = 4;

    private static readonly ConcurrentQueue<DateTimeOffset> RefreshWindow = new();
    private static readonly object RefreshLock = new();

    private readonly ZohoBiginOptions _options = options.Value;

    public bool IsEnabled => _options.Enabled && !string.IsNullOrWhiteSpace(_options.ClientId);
    public bool IsRedirectConfigured => !string.IsNullOrWhiteSpace(_options.RedirectUri);

    public IReadOnlyList<string> RequiredReadScopes =>
        _options.RequiredReadScopes is { Length: > 0 }
            ? (_options.IncludeNotesModule
                ? _options.RequiredReadScopes
                : _options.RequiredReadScopes.Where(s => !s.Contains(".notes.", StringComparison.OrdinalIgnoreCase)).ToArray())
            : ZohoBiginOptions.DefaultRequiredReadScopes;

    public Result<ZohoBiginAuthorizeUrlDto> BuildAuthorizeUrl(
        ZohoBiginDataCenter dataCenter,
        string? redirectUriOverride)
    {
        if (!IsEnabled)
            return Error.Validation("ZBIGIN_DISABLED", "Zoho Bigin integration is disabled in configuration.");

        var redirectUri = !string.IsNullOrWhiteSpace(redirectUriOverride)
            ? redirectUriOverride.Trim()
            : _options.RedirectUri.Trim();

        if (string.IsNullOrWhiteSpace(redirectUri))
        {
            return Error.Validation(
                "ZBIGIN_REDIRECT_URI_MISSING",
                "Configure Integrations:ZohoBigin:RedirectUri for browser OAuth Redirect, or use Zoho Self-Client Grant Code mode.");
        }

        var region = ZohoBiginRegionEndpoints.Resolve(dataCenter);
        var state = $"{dataCenter}:{Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant()}";
        var scopes = RequiredReadScopes;
        var scopeParam = string.Join(',', scopes);

        var url = $"{region.AccountsBaseUrl}/oauth/v2/auth"
            + $"?scope={Uri.EscapeDataString(scopeParam)}"
            + $"&client_id={Uri.EscapeDataString(_options.ClientId.Trim())}"
            + "&response_type=code"
            + "&access_type=offline"
            + "&prompt=consent"
            + $"&redirect_uri={Uri.EscapeDataString(redirectUri)}"
            + $"&state={Uri.EscapeDataString(state)}";

        return new ZohoBiginAuthorizeUrlDto(url, dataCenter.ToString(), state, scopes);
    }

    public async Task<Result<ZohoBiginTokenExchangeResult>> ExchangeAuthorizationCodeAsync(
        ZohoBiginDataCenter dataCenter,
        string authorizationCode,
        string? redirectUriOverride,
        bool isSelfClient,
        CancellationToken ct)
    {
        if (!IsEnabled)
            return Error.Validation("ZBIGIN_DISABLED", "Zoho Bigin integration is disabled in configuration.");
        if (string.IsNullOrWhiteSpace(authorizationCode))
            return Error.Validation("ZBIGIN_AUTH_CODE_REQUIRED", "Authorization or Self-Client grant code is required.");

        var clientSecret = await secretVaultResolver.ResolveSecretAsync(
            CredentialVaultReference.Create(_options.ClientSecretVaultRef), ct);

        var form = new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["client_id"] = _options.ClientId.Trim(),
            ["client_secret"] = clientSecret.Trim(),
            ["code"] = authorizationCode.Trim()
        };

        if (!isSelfClient)
        {
            var redirectUri = !string.IsNullOrWhiteSpace(redirectUriOverride)
                ? redirectUriOverride.Trim()
                : _options.RedirectUri.Trim();
            if (!string.IsNullOrWhiteSpace(redirectUri))
                form["redirect_uri"] = redirectUri;
        }

        return await PostTokenFormAsync(dataCenter, form, ct);
    }

    public async Task<Result<ZohoBiginTokenExchangeResult>> RefreshAccessTokenAsync(
        ZohoBiginDataCenter dataCenter,
        string refreshToken,
        CancellationToken ct)
    {
        if (!IsEnabled)
            return Error.Validation("ZBIGIN_DISABLED", "Zoho Bigin integration is disabled in configuration.");
        if (string.IsNullOrWhiteSpace(refreshToken))
            return Error.Validation("ZBIGIN_REFRESH_TOKEN_MISSING", "No Zoho refresh token is stored.");

        if (!TryAcquireRefreshSlot(timeProvider.GetUtcNow()))
        {
            return Error.Conflict(
                "ZBIGIN_TOKEN_THROTTLE_GUARD",
                "Zoho OAuth token refresh paused to stay safely under Zoho's 5 requests/minute ceiling. Retry in 20 seconds.");
        }

        var clientSecret = await secretVaultResolver.ResolveSecretAsync(
            CredentialVaultReference.Create(_options.ClientSecretVaultRef), ct);

        var form = new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["client_id"] = _options.ClientId.Trim(),
            ["client_secret"] = clientSecret.Trim(),
            ["refresh_token"] = refreshToken.Trim()
        };

        return await PostTokenFormAsync(dataCenter, form, ct);
    }

    public async Task RevokeTokenBestEffortAsync(ZohoBiginDataCenter dataCenter, string token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token)) return;
        try
        {
            var region = ZohoBiginRegionEndpoints.Resolve(dataCenter);
            var client = httpClientFactory.CreateClient(OAuthHttpClientName);
            using var content = new FormUrlEncodedContent(new Dictionary<string, string> { ["token"] = token.Trim() });
            using var _ = await client.PostAsync($"{region.AccountsBaseUrl}/oauth/v2/token/revoke", content, ct);
        }
        catch
        {
            // Best-effort revocation only.
        }
    }

    public bool TryAcquireRefreshSlot(DateTimeOffset utcNow)
    {
        lock (RefreshLock)
        {
            var cutoff = utcNow.AddSeconds(-60);
            while (RefreshWindow.TryPeek(out var oldest) && oldest < cutoff)
                RefreshWindow.TryDequeue(out _);

            if (RefreshWindow.Count >= MaxRefreshesPerMinute)
                return false;

            RefreshWindow.Enqueue(utcNow);
            return true;
        }
    }

    public static void ResetThrottleWindowForTests()
    {
        lock (RefreshLock)
        {
            while (RefreshWindow.TryDequeue(out _)) { }
        }
    }

    private async Task<Result<ZohoBiginTokenExchangeResult>> PostTokenFormAsync(
        ZohoBiginDataCenter dataCenter,
        Dictionary<string, string> form,
        CancellationToken ct)
    {
        var region = ZohoBiginRegionEndpoints.Resolve(dataCenter);
        var client = httpClientFactory.CreateClient(OAuthHttpClientName);
        using var content = new FormUrlEncodedContent(form);
        using var resp = await client.PostAsync($"{region.AccountsBaseUrl}/oauth/v2/token", content, ct);
        var body = await resp.Content.ReadAsStringAsync(ct);

        if (!resp.IsSuccessStatusCode)
        {
            return Error.Validation(
                "ZBIGIN_OAUTH_HTTP_ERROR",
                $"Zoho OAuth token endpoint returned HTTP {(int)resp.StatusCode} for DC {dataCenter}.");
        }

        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        if (root.TryGetProperty("error", out var errProp))
        {
            var errCode = errProp.GetString() ?? "oauth_error";
            var errDesc = root.TryGetProperty("error_description", out var d) ? d.GetString() : null;
            return Error.Validation("ZBIGIN_OAUTH_ERROR", $"Zoho OAuth rejected request ({errCode}): {errDesc ?? "Verify DC region, Client ID/Secret, and 2-minute code expiry."}");
        }

        var accessToken = root.TryGetProperty("access_token", out var at) ? at.GetString() : null;
        if (string.IsNullOrWhiteSpace(accessToken))
            return Error.Validation("ZBIGIN_ACCESS_TOKEN_MISSING", "Zoho OAuth response did not include access_token.");

        var refreshToken = root.TryGetProperty("refresh_token", out var rt) ? rt.GetString() : null;
        var apiDomain = root.TryGetProperty("api_domain", out var ad) ? ad.GetString() : null;
        var expiresIn = root.TryGetProperty("expires_in", out var ei) && ei.TryGetInt32(out var secs) ? secs : 3600;
        var scope = root.TryGetProperty("scope", out var sc) ? sc.GetString() : null;

        return new ZohoBiginTokenExchangeResult(
            AccessToken: accessToken,
            RefreshToken: refreshToken,
            AccessTokenExpiresAtUtc: timeProvider.GetUtcNow().AddSeconds(Math.Max(300, expiresIn)),
            ApiDomain: apiDomain,
            GrantedScopes: string.IsNullOrWhiteSpace(scope) ? string.Join(',', RequiredReadScopes) : scope);
    }
}
