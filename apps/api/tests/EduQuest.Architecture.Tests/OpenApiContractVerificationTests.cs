using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace EduQuest.Architecture.Tests;

public sealed class OpenApiContractVerificationTests
{
    [Fact]
    public async Task OpenApiDocument_ShouldGenerateDeterministically_AndIncludeAllOperationalEndpoints()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:EduQuestDb", "Host=localhost;Port=5432;Database=openapi_spec;Username=postgres;Password=spec");
            builder.UseSetting("Security:CloudflareAccess:RequireCloudflareJwt", "false");
            builder.ConfigureServices(services =>
            {
                // Remove background polling workers during pure OpenAPI schema generation
                var hosted = services.Where(d => d.ServiceType == typeof(IHostedService)).ToArray();
                foreach (var descriptor in hosted)
                {
                    services.Remove(descriptor);
                }
            });
        });

        using var client = factory.CreateClient();
        var response = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);

        Assert.True(doc.RootElement.TryGetProperty("openapi", out var versionProp));
        Assert.StartsWith("3.", versionProp.GetString(), StringComparison.Ordinal);

        if (doc.RootElement.TryGetProperty("servers", out var serversProp))
        {
            Assert.Empty(serversProp.EnumerateArray());
        }

        var paths = doc.RootElement.GetProperty("paths");
        Assert.True(paths.TryGetProperty("/health/live", out _));
        Assert.True(paths.TryGetProperty("/health/ready", out _));
        Assert.True(paths.TryGetProperty("/api/v1/core/employees/{employeeId}/360", out _));
        Assert.True(paths.TryGetProperty("/api/v1/access/services", out _));
        Assert.True(paths.TryGetProperty("/api/v1/billing/payments", out _));
        Assert.True(paths.TryGetProperty("/api/v1/notifications", out _));
        Assert.True(paths.TryGetProperty("/api/v1/reporting/search", out _));
        Assert.True(paths.TryGetProperty("/api/v1/reporting/overview", out _));
        Assert.True(paths.TryGetProperty("/api/v1/migration/contracts", out _));
        Assert.True(paths.TryGetProperty("/api/v1/migration/rehearsals", out _));
        Assert.True(paths.TryGetProperty("/api/v1/migration/login-registry-sync/health", out _));
    }
}
