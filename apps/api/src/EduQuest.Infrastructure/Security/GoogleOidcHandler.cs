using EduQuest.Application.Abstractions.Security;
using Google.Apis.Auth;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.Security;

public sealed class GoogleOidcOptions
{
    public const string SectionName = "Security:GoogleOidc";
    public string ClientId { get; set; } = string.Empty;
    public string? HostedDomain { get; set; }
}

public sealed class GoogleOidcHandler(IOptions<GoogleOidcOptions> options) : IGoogleOidcTokenValidator
{
    private readonly GoogleOidcOptions _options = options.Value;

    public async Task<GoogleOidcClaims> ValidateIdTokenAsync(string idToken, CancellationToken ct)
    {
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

            var payload = await GoogleJsonWebSignature.ValidateAsync(idToken, settings);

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
    }
}
