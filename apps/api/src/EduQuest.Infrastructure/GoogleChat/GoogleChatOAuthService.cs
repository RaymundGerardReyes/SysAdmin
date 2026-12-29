using System.Net.Http.Headers;
using System.Text.Json;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.Users;
using EduQuest.Infrastructure.Observability;
using EduQuest.Infrastructure.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.GoogleChat;

public sealed class GoogleChatOAuthService(
    IHttpClientFactory httpClientFactory,
    ISecretVaultResolver secretVaultResolver,
    IOptions<GoogleChatInboxOptions> inboxOptions,
    IOptions<GoogleOidcOptions> oidcOptions,
    TimeProvider timeProvider,
    ILogger<GoogleChatOAuthService> logger)
    : IGoogleChatOAuthService
{
    private readonly GoogleChatInboxOptions _options = inboxOptions.Value;
    private readonly GoogleOidcOptions _oidcOptions = oidcOptions.Value;

    public bool IsEnabled => _options.Enabled;
    public IReadOnlyList<string> RequiredScopes => _options.RequiredScopes;
    public string? ActiveGcpProjectNumber => ExtractGcpProjectNumber(ResolveClientId());

    public async Task<Result<GoogleChatOAuthExchangeResult>> ExchangeAuthorizationCodeAsync(
        string authorizationCode,
        CancellationToken ct)
    {
        if (!_options.Enabled)
            return Error.PreconditionFailed("GCHAT_INBOX_DISABLED", "Personal Google Chat Inbox is disabled in this environment.");

        var clientId = ResolveClientId();
        if (string.IsNullOrWhiteSpace(clientId))
            return Error.Unexpected("GCHAT_OAUTH_MISCONFIGURED", "Google OAuth ClientId is not configured.");

        if (!string.IsNullOrWhiteSpace(_options.ClientId) &&
            !string.IsNullOrWhiteSpace(_oidcOptions.ClientId) &&
            !string.Equals(_options.ClientId.Trim(), _oidcOptions.ClientId.Trim(), StringComparison.Ordinal))
        {
            logger.LogWarning(
                "Google Chat OAuth ClientId ({ChatClientId}) differs from Login OIDC ClientId ({LoginClientId}). Ensure GOOGLE_CHAT_OAUTH_CLIENT_SECRET and Authorized JavaScript origins match the Chat ClientId.",
                SensitiveLogMasker.MaskClientId(_options.ClientId),
                SensitiveLogMasker.MaskClientId(_oidcOptions.ClientId));
        }

        string clientSecret;
        try
        {
            clientSecret = await secretVaultResolver.ResolveSecretAsync(
                CredentialVaultReference.Create(_options.ClientSecretVaultRef), ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to resolve Google Chat OAuth client secret.");
            return Error.Unexpected("GCHAT_OAUTH_SECRET_UNAVAILABLE", "Google Chat OAuth client secret could not be resolved.");
        }

        using var client = httpClientFactory.CreateClient("GoogleChatOAuth");
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["code"] = authorizationCode.Trim(),
            ["client_id"] = clientId,
            ["client_secret"] = clientSecret,
            ["redirect_uri"] = "postmessage",
            ["grant_type"] = "authorization_code"
        });

        HttpResponseMessage tokenResp;
        try
        {
            tokenResp = await client.PostAsync(_options.TokenEndpoint, form, ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Google OAuth token exchange HTTP call failed.");
            return Error.Unexpected("GCHAT_OAUTH_EXCHANGE_FAILED", "Could not reach Google OAuth token endpoint.");
        }

        using (tokenResp)
        {
            var body = await tokenResp.Content.ReadAsStringAsync(ct);
            if (!tokenResp.IsSuccessStatusCode)
            {
                var oauthError = TryExtractOAuthErrorCode(body);
                logger.LogWarning(
                    "Google OAuth code exchange rejected ({StatusCode}, oauthError={OAuthError}).",
                    (int)tokenResp.StatusCode,
                    oauthError ?? "unknown");

                return string.Equals(oauthError, "invalid_client", StringComparison.OrdinalIgnoreCase)
                    ? Error.Unexpected(
                        "GCHAT_OAUTH_INVALID_CLIENT",
                        $"Google rejected the OAuth client credentials (invalid_client) for client {clientId}. Verify GOOGLE_CHAT_OAUTH_CLIENT_SECRET in .env matches this exact Web OAuth Client ID.")
                    : Error.Validation(
                        "GCHAT_OAUTH_CODE_INVALID",
                        $"Google rejected the authorization code ({oauthError ?? $"HTTP {(int)tokenResp.StatusCode}"}). Please retry connecting.");
            }

            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            var accessToken = root.TryGetProperty("access_token", out var at) ? at.GetString() : null;
            var refreshToken = root.TryGetProperty("refresh_token", out var rt) ? rt.GetString() : null;
            var scope = root.TryGetProperty("scope", out var sc) ? sc.GetString() ?? string.Empty : string.Empty;
            var expiresIn = root.TryGetProperty("expires_in", out var exp) && exp.TryGetInt32(out var secs) ? secs : 3600;

            if (string.IsNullOrWhiteSpace(accessToken))
                return Error.Unexpected("GCHAT_OAUTH_TOKEN_MISSING", "Google did not return an access token.");

            var userInfo = await FetchUserInfoAsync(client, accessToken, ct);
            if (userInfo.IsFailure) return userInfo.Error;

            return new GoogleChatOAuthExchangeResult(
                GoogleSubject: userInfo.Value.Sub,
                GoogleEmail: userInfo.Value.Email,
                GrantedScopes: scope,
                AccessToken: accessToken,
                RefreshToken: refreshToken,
                AccessTokenExpiresAtUtc: timeProvider.GetUtcNow().AddSeconds(Math.Max(60, expiresIn - 30)));
        }
    }

    public async Task<Result<GoogleChatOAuthRefreshResult>> RefreshAccessTokenAsync(
        string refreshToken,
        CancellationToken ct)
    {
        if (!_options.Enabled)
            return Error.PreconditionFailed("GCHAT_INBOX_DISABLED", "Personal Google Chat Inbox is disabled.");

        var clientId = ResolveClientId();
        var clientSecret = await secretVaultResolver.ResolveSecretAsync(
            CredentialVaultReference.Create(_options.ClientSecretVaultRef), ct);

        using var client = httpClientFactory.CreateClient("GoogleChatOAuth");
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["refresh_token"] = refreshToken,
            ["client_id"] = clientId,
            ["client_secret"] = clientSecret,
            ["grant_type"] = "refresh_token"
        });

        using var resp = await client.PostAsync(_options.TokenEndpoint, form, ct);
        var body = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode)
        {
            var isInvalidGrant = body.Contains("invalid_grant", StringComparison.OrdinalIgnoreCase);
            return isInvalidGrant
                ? Error.Unauthorized("GCHAT_REAUTH_REQUIRED", "Google Chat session expired or was revoked. Please reconnect.")
                : Error.Unexpected("GCHAT_OAUTH_REFRESH_FAILED", "Failed to refresh Google Chat access token.");
        }

        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        var accessToken = root.TryGetProperty("access_token", out var at) ? at.GetString() : null;
        var expiresIn = root.TryGetProperty("expires_in", out var exp) && exp.TryGetInt32(out var secs) ? secs : 3600;
        if (string.IsNullOrWhiteSpace(accessToken))
            return Error.Unexpected("GCHAT_OAUTH_TOKEN_MISSING", "Google refresh response omitted access_token.");

        return new GoogleChatOAuthRefreshResult(
            accessToken,
            timeProvider.GetUtcNow().AddSeconds(Math.Max(60, expiresIn - 30)));
    }

    public async Task RevokeTokenBestEffortAsync(string token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token)) return;
        try
        {
            using var client = httpClientFactory.CreateClient("GoogleChatOAuth");
            using var form = new FormUrlEncodedContent(new Dictionary<string, string> { ["token"] = token });
            await client.PostAsync(_options.RevokeEndpoint, form, ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Best-effort Google OAuth token revocation failed.");
        }
    }

    private async Task<Result<(string Sub, string Email)>> FetchUserInfoAsync(
        HttpClient client,
        string accessToken,
        CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, _options.UserInfoEndpoint);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        using var resp = await client.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode)
            return Error.Unauthorized("GCHAT_USERINFO_FAILED", "Could not verify connected Google Workspace identity.");

        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        var sub = doc.RootElement.TryGetProperty("sub", out var s) ? s.GetString() : null;
        var email = doc.RootElement.TryGetProperty("email", out var e) ? e.GetString() : null;
        if (string.IsNullOrWhiteSpace(sub) || string.IsNullOrWhiteSpace(email))
            return Error.Unauthorized("GCHAT_USERINFO_INCOMPLETE", "Google user profile did not include sub and email.");

        return (sub, email);
    }

    private string ResolveClientId() =>
        !string.IsNullOrWhiteSpace(_options.ClientId) ? _options.ClientId.Trim() : _oidcOptions.ClientId.Trim();

    internal static string? ExtractGcpProjectNumber(string? clientId)
    {
        if (string.IsNullOrWhiteSpace(clientId)) return null;
        var dash = clientId.Trim().IndexOf('-');
        if (dash <= 0) return null;
        var prefix = clientId.Trim()[..dash];
        return prefix.All(char.IsDigit) ? prefix : null;
    }

    private static string? TryExtractOAuthErrorCode(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            return doc.RootElement.TryGetProperty("error", out var err) ? err.GetString() : null;
        }
        catch
        {
            return null;
        }
    }
}
