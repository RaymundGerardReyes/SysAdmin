using Microsoft.AspNetCore.Hosting;

namespace EduQuest.Integration.Tests.Fixtures;

internal static class IntegrationTestWebHostExtensions
{
    public static IWebHostBuilder ConfigureStagingTestHost(
        this IWebHostBuilder builder,
        string connectionString)
    {
        builder.UseEnvironment("Staging");
        builder.UseSetting("ConnectionStrings:EduQuestDb", connectionString);
        builder.UseSetting("Security:CloudflareAccess:RequireCloudflareJwt", "true");
        builder.UseSetting("Security:CloudflareAccess:TeamDomain", "https://integration-test.cloudflareaccess.com");
        builder.UseSetting("Security:CloudflareAccess:AudienceTag", "integration-test-audience-tag");
        builder.UseSetting("Security:GoogleOidc:ClientId", "integration-test-google-client-id.apps.googleusercontent.com");
        // Test-only key (32 zero bytes); real keys come from the encrypted environment.
        builder.UseSetting("VaultSecrets:SERVICE_ACCOUNT_PASSWORD_KEY", Convert.ToBase64String(new byte[32]));
        return builder;
    }
}
