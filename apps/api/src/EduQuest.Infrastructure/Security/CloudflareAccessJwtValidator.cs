using EduQuest.Application.Abstractions.Security;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Tokens;

namespace EduQuest.Infrastructure.Security;

public sealed class CloudflareAccessOptions
{
    public const string SectionName = "Security:CloudflareAccess";

    public string TeamDomain { get; set; } = string.Empty;
    public string AudienceTag { get; set; } = string.Empty;
    public bool RequireCloudflareJwt { get; set; } = true;
    public string[] TrustedProxyCidrs { get; set; } = [];
    public string[] TrustedProxyIps { get; set; } = [];
}

public sealed class CloudflareAccessJwtValidator : ICloudflareAccessJwtValidator
{
    private readonly CloudflareAccessOptions _options;
    private readonly JsonWebTokenHandler _tokenHandler = new();
    private readonly ConfigurationManager<JsonWebKeySet>? _jwksManager;

    public CloudflareAccessJwtValidator(
        IOptions<CloudflareAccessOptions> options,
        IHttpClientFactory httpClientFactory)
    {
        _options = options.Value;

        if (!string.IsNullOrWhiteSpace(_options.TeamDomain))
        {
            var issuer = _options.TeamDomain.TrimEnd('/');
            var certsEndpoint = $"{issuer}/cdn-cgi/access/certs";
            var httpClient = httpClientFactory.CreateClient("CloudflareAccessJwks");
            var retriever = new HttpDocumentRetriever(httpClient) { RequireHttps = true };

            _jwksManager = new ConfigurationManager<JsonWebKeySet>(
                certsEndpoint,
                new JsonWebKeySetDocumentRetriever(),
                retriever)
            {
                AutomaticRefreshInterval = TimeSpan.FromHours(6),
                RefreshInterval = TimeSpan.FromMinutes(5)
            };
        }
    }

    public async Task<CloudflareJwtValidationResult> ValidateAsync(string token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return CloudflareJwtValidationResult.Invalid("CF_JWT_MISSING", "Cloudflare Access token is missing.");
        }

        if (_jwksManager is null || string.IsNullOrWhiteSpace(_options.AudienceTag))
        {
            return CloudflareJwtValidationResult.Invalid(
                "CF_JWT_NOT_CONFIGURED",
                "Cloudflare Access validation is not configured.");
        }

        JsonWebKeySet jwks;
        try
        {
            jwks = await _jwksManager.GetConfigurationAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return CloudflareJwtValidationResult.Invalid("CF_JWKS_UNAVAILABLE", "Cloudflare Access signing keys could not be retrieved.");
        }
        var issuer = _options.TeamDomain.TrimEnd('/');

        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = issuer,
            ValidateAudience = true,
            ValidAudience = _options.AudienceTag,
            ValidateIssuerSigningKey = true,
            IssuerSigningKeys = jwks.GetSigningKeys(),
            ValidateLifetime = true,
            RequireExpirationTime = true,
            RequireSignedTokens = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };

        var result = await _tokenHandler.ValidateTokenAsync(token, validationParameters);
        if (!result.IsValid || result.ClaimsIdentity is null)
        {
            return CloudflareJwtValidationResult.Invalid(
                "CF_JWT_INVALID",
                "Cloudflare Access token signature or claims failed verification.");
        }

        var subject = result.ClaimsIdentity.FindFirst("sub")?.Value;
        var email = result.ClaimsIdentity.FindFirst("email")?.Value;
        var sidClaim = result.ClaimsIdentity.FindFirst("sid")?.Value;

        if (string.IsNullOrWhiteSpace(subject))
        {
            return CloudflareJwtValidationResult.Invalid(
                "CF_JWT_MISSING_SUB",
                "Cloudflare Access token is missing a subject claim.");
        }

        Guid? sessionId = Guid.TryParse(sidClaim, out var parsedSid) ? parsedSid : null;

        return new CloudflareJwtValidationResult(
            IsValid: true,
            Subject: subject,
            Email: email,
            SessionId: sessionId,
            Roles: [],
            Permissions: []);
    }

    private sealed class JsonWebKeySetDocumentRetriever : IConfigurationRetriever<JsonWebKeySet>
    {
        public async Task<JsonWebKeySet> GetConfigurationAsync(
            string address,
            IDocumentRetriever retriever,
            CancellationToken cancel)
        {
            var document = await retriever.GetDocumentAsync(address, cancel);
            return new JsonWebKeySet(document);
        }
    }
}
