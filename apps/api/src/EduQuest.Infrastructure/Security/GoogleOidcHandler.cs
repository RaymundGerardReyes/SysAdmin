using EduQuest.Application.Abstractions.Security;
using Google.Apis.Auth;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.Security;

public sealed class GoogleOidcOptions
{
    public const string SectionName = "Security:GoogleOidc";
    public string ClientId { get; set; } = string.Empty;
    public string? HostedDomain { get; set; }
    public bool RequireVerifiedEmail { get; set; } = true;
}

public sealed class GoogleOidcHandler(IOptions<GoogleOidcOptions> options) : IGoogleOidcTokenValidator
{
    private static readonly HashSet<string> AllowedGoogleIssuers = new(StringComparer.Ordinal)
    {
        "https://accounts.google.com",
        "accounts.google.com"
    };

    private readonly GoogleOidcOptions _options = options.Value;

    public async Task<GoogleOidcClaims> ValidateIdTokenAsync(string idToken, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(idToken))
        {
            return GoogleOidcClaims.Invalid("GOOGLE_OIDC_TOKEN_MISSING", "Google ID token is required.");
        }

        if (string.IsNullOrWhiteSpace(_options.ClientId))
        {
            return GoogleOidcClaims.Invalid("GOOGLE_OIDC_NOT_CONFIGURED", "Google OIDC ClientId is not configured.");
        }

        try
        {
            var settings = new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = [_options.ClientId],
                HostedDomain = string.IsNullOrWhiteSpace(_options.HostedDomain) ? null : _options.HostedDomain
            };

            var payload = await GoogleJsonWebSignature.ValidateAsync(idToken.Trim(), settings);

            if (string.IsNullOrWhiteSpace(payload.Issuer) || !AllowedGoogleIssuers.Contains(payload.Issuer))
            {
                return GoogleOidcClaims.Invalid("GOOGLE_OIDC_ISSUER_INVALID", "Google ID token issuer is not trusted.");
            }

            if (string.IsNullOrWhiteSpace(payload.Subject) || string.IsNullOrWhiteSpace(payload.Email))
            {
                return GoogleOidcClaims.Invalid("GOOGLE_OIDC_CLAIMS_INCOMPLETE", "Google ID token is missing required subject or email claims.");
            }

            if (_options.RequireVerifiedEmail && !payload.EmailVerified)
            {
                return GoogleOidcClaims.Invalid("GOOGLE_OIDC_EMAIL_UNVERIFIED", "Google account email must be verified.");
            }

            return new GoogleOidcClaims(
                IsValid: true,
                Subject: payload.Subject,
                Email: payload.Email,
                EmailVerified: payload.EmailVerified,
                DisplayName: payload.Name);
        }
        catch (InvalidJwtException)
        {
            return GoogleOidcClaims.Invalid("GOOGLE_OIDC_INVALID", "Google ID token signature, audience, or lifetime is invalid.");
        }
        catch (ArgumentException)
        {
            return GoogleOidcClaims.Invalid("GOOGLE_OIDC_MALFORMED", "Google ID token format is invalid.");
        }
        catch (HttpRequestException)
        {
            return GoogleOidcClaims.Invalid("GOOGLE_OIDC_JWKS_UNAVAILABLE", "Unable to retrieve Google OIDC signing keys; failing closed.");
        }
    }
}
