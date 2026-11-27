using EduQuest.Domain.Identity.Users;
using EduQuest.Infrastructure;
using EduQuest.Infrastructure.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Xunit;

namespace EduQuest.Architecture.Tests;

public sealed class SecurityHardeningTests
{
    [Fact]
    public async Task SecretVaultResolver_ShouldRejectUnsafeSchemesTraversalAndPlaceholders_AndResolveValidSecrets()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["VaultSecrets:STRIPE/API_KEY"] = "sk_live_verified_token_999",
                ["VaultSecrets:WEAK_KEY"] = "changeme"
            })
            .Build();

        var resolver = new SecretVaultResolver(config);

        var resolved = await resolver.ResolveSecretAsync(
            CredentialVaultReference.Create("vault://STRIPE/API_KEY"),
            CancellationToken.None);
        Assert.Equal("sk_live_verified_token_999", resolved);

        Assert.Throws<EduQuest.Domain.Common.DomainException>(() =>
            CredentialVaultReference.Create("http://STRIPE/API_KEY"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            resolver.ResolveSecretAsync(CredentialVaultReference.Create("vault://../ETC/PASSWD"), CancellationToken.None));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            resolver.ResolveSecretAsync(CredentialVaultReference.Create("vault://WEAK_KEY"), CancellationToken.None));
    }

    [Fact]
    public async Task ProductionSecurityStartupValidator_ShouldFailFastOutsideDevelopment_WhenEdgeOrOidcMisconfigured()
    {
        var prodEnv = new StubHostEnvironment("Production");
        var resolver = new SecretVaultResolver(new ConfigurationBuilder().Build());

        var badValidator = new ProductionSecurityStartupValidator(
            prodEnv,
            Options.Create(new CloudflareAccessOptions { RequireCloudflareJwt = false }),
            Options.Create(new GoogleOidcOptions { ClientId = "client-123" }),
            Options.Create(new SecretVaultOptions()),
            resolver);

        await Assert.ThrowsAsync<InvalidOperationException>(() => badValidator.StartAsync(CancellationToken.None));

        var goodValidator = new ProductionSecurityStartupValidator(
            prodEnv,
            Options.Create(new CloudflareAccessOptions
            {
                RequireCloudflareJwt = true,
                TeamDomain = "https://eduquest.cloudflareaccess.com",
                AudienceTag = "aud-tag-123"
            }),
            Options.Create(new GoogleOidcOptions { ClientId = "client-123.apps.googleusercontent.com" }),
            Options.Create(new SecretVaultOptions()),
            resolver);

        await goodValidator.StartAsync(CancellationToken.None);
    }

    [Fact]
    public async Task GoogleOidcHandler_ShouldFailClosedOnMissingOrMalformedTokens()
    {
        var unconfigured = new GoogleOidcHandler(Options.Create(new GoogleOidcOptions { ClientId = "" }));
        var missingTokenRes = await unconfigured.ValidateIdTokenAsync("   ", CancellationToken.None);
        Assert.False(missingTokenRes.IsValid);
        Assert.Equal("GOOGLE_OIDC_TOKEN_MISSING", missingTokenRes.FailureCode);

        var unconfiguredRes = await unconfigured.ValidateIdTokenAsync("header.payload.sig", CancellationToken.None);
        Assert.False(unconfiguredRes.IsValid);
        Assert.Equal("GOOGLE_OIDC_NOT_CONFIGURED", unconfiguredRes.FailureCode);

        var configured = new GoogleOidcHandler(Options.Create(new GoogleOidcOptions
        {
            ClientId = "test-client.apps.googleusercontent.com"
        }));
        var malformedRes = await configured.ValidateIdTokenAsync("not-a-valid-jwt", CancellationToken.None);
        Assert.False(malformedRes.IsValid);
        Assert.Contains(malformedRes.FailureCode, new[] { "GOOGLE_OIDC_INVALID", "GOOGLE_OIDC_MALFORMED" });
    }

    [Fact]
    public void InfrastructureDi_ShouldNeverRegisterSlice0FallbackGuards_AndMustRegisterStartupValidator()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:EduQuestDb"] = "Host=localhost;Port=5432;Database=arch_test;Username=postgres;Password=arch"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddEduQuestInfrastructure(config);

        var implNames = services
            .Where(d => d.ImplementationType is not null)
            .Select(d => d.ImplementationType!.Name)
            .ToArray();

        Assert.DoesNotContain("FailClosedSessionRevocationChecker", implNames);
        Assert.DoesNotContain("FailClosedServerAuthorizationService", implNames);
        Assert.DoesNotContain("FailClosedSchemaContractDetector", implNames);
        Assert.DoesNotContain("Slice0AuditTrailWriter", implNames);
        Assert.Contains(nameof(ProductionSecurityStartupValidator), implNames);
    }

    private sealed class StubHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "EduQuest.Api";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
