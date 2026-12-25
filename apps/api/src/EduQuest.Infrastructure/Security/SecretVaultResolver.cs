using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Identity.Users;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.Security;

public sealed class SecretVaultOptions
{
    public const string SectionName = "Security:Vault";
    public string[] RequiredSecretReferences { get; set; } = [];
}

public sealed class SecretVaultResolver(IConfiguration configuration) : ISecretVaultResolver
{
    // Aligned with CredentialVaultReference, Application validators, Frontend Zod schema, and SecretRedactionSanitizer.
    // Do not add external provider schemes (e.g., gcp-sm, aws-sm) until their concrete provider adapter is implemented and approved.
    private static readonly HashSet<string> AllowedSchemes = new(StringComparer.OrdinalIgnoreCase)
    {
        "vault",
        "dotenvx",
        "env"
    };

    private static readonly HashSet<string> DisallowedPlaceholders = new(StringComparer.OrdinalIgnoreCase)
    {
        "changeme",
        "replace_me",
        "todo",
        "placeholder"
    };

    public Task<string> ResolveSecretAsync(CredentialVaultReference reference, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(reference);

        var uri = reference.ReferenceUri?.Trim() ?? string.Empty;
        var separatorIndex = uri.IndexOf("://", StringComparison.Ordinal);
        if (separatorIndex <= 0)
        {
            throw new InvalidOperationException(
                "Secret reference must include an explicit vault scheme (e.g., vault:// or dotenvx://).");
        }

        var scheme = uri[..separatorIndex];
        if (!AllowedSchemes.Contains(scheme))
        {
            throw new InvalidOperationException(
                $"Secret reference scheme '{scheme}' is not permitted by SecretVaultResolver.");
        }

        var key = uri[(separatorIndex + 3)..].Trim();
        if (string.IsNullOrWhiteSpace(key) || key.Contains("..", StringComparison.Ordinal) || key.Any(char.IsWhiteSpace))
        {
            throw new InvalidOperationException(
                $"Secret reference '{uri}' contains an invalid or unsafe key path.");
        }

        var normalizedConfigKey = key.Replace('/', ':');
        var value = Environment.GetEnvironmentVariable(key)
            ?? configuration[$"VaultSecrets:{key}"]
            ?? configuration[$"VaultSecrets:{normalizedConfigKey}"];

        if (string.IsNullOrWhiteSpace(value) || DisallowedPlaceholders.Contains(value.Trim()))
        {
            throw new InvalidOperationException(
                $"Secret reference '{uri}' could not be resolved from configured vault/dotenvx providers.");
        }

        return Task.FromResult(value);
    }
}

/// <summary>
/// Fail-fast startup validator ensuring production deployments never boot with missing
/// Cloudflare Access, Google OIDC, or required vault secret configuration.
/// </summary>
public sealed class ProductionSecurityStartupValidator(
    IHostEnvironment environment,
    IOptions<CloudflareAccessOptions> cloudflareOptions,
    IOptions<GoogleOidcOptions> googleOptions,
    IOptions<SecretVaultOptions> vaultOptions,
    ISecretVaultResolver secretVaultResolver)
    : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (environment.IsDevelopment())
        {
            return;
        }

        var cf = cloudflareOptions.Value;
        if (!cf.RequireCloudflareJwt)
        {
            throw new InvalidOperationException(
                "Security:CloudflareAccess:RequireCloudflareJwt cannot be false outside Development.");
        }

        if (string.IsNullOrWhiteSpace(cf.TeamDomain) ||
            !cf.TeamDomain.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(cf.AudienceTag))
        {
            throw new InvalidOperationException(
                "Cloudflare Access TeamDomain (https://) and AudienceTag must be configured outside Development.");
        }

        if (string.IsNullOrWhiteSpace(googleOptions.Value.ClientId))
        {
            throw new InvalidOperationException(
                "Security:GoogleOidc:ClientId must be configured outside Development.");
        }

        foreach (var requiredRef in vaultOptions.Value.RequiredSecretReferences)
        {
            await secretVaultResolver.ResolveSecretAsync(
                CredentialVaultReference.Create(requiredRef),
                cancellationToken);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
