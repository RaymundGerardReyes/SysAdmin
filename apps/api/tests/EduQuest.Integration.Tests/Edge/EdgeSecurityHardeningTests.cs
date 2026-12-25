using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EduQuest.Integration.Tests.Fixtures;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace EduQuest.Integration.Tests.Edge;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class EdgeSecurityHardeningTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task SecurityHeadersMiddleware_ShouldEmitBaselineHeadersOnApiResponses()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("strict-origin-when-cross-origin", response.Headers.GetValues("Referrer-Policy").Single());
        Assert.Contains("geolocation=()", response.Headers.GetValues("Permissions-Policy").Single());
    }

    [Fact]
    public async Task AuthStrictRateLimiter_ShouldReturn429ProblemDetails_WhenWindowExceeded()
    {
        await using var factory = CreateFactory(authStrictPermitLimit: 2);
        using var client = factory.CreateClient();

        // First 2 requests are permitted through the rate limiter (they fail auth/validation downstream, not 429).
        for (var i = 0; i < 2; i++)
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/google/complete-login")
            {
                Content = JsonContent.Create(new { idToken = "invalid-test-token" })
            };
            req.Headers.Add("Idempotency-Key", $"rate-limit-test-{i}");
            var resp = await client.SendAsync(req);
            Assert.NotEqual(HttpStatusCode.TooManyRequests, resp.StatusCode);
        }

        // 3rd request within the same window must be rejected with 429 ProblemDetails + Retry-After.
        using var blockedReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/google/complete-login")
        {
            Content = JsonContent.Create(new { idToken = "invalid-test-token" })
        };
        blockedReq.Headers.Add("Idempotency-Key", "rate-limit-test-blocked");
        var blockedResp = await client.SendAsync(blockedReq);

        Assert.Equal(HttpStatusCode.TooManyRequests, blockedResp.StatusCode);
        Assert.Equal("application/problem+json", blockedResp.Content.Headers.ContentType?.MediaType);
        Assert.True(blockedResp.Headers.TryGetValues("Retry-After", out var retryAfter) && retryAfter.Any());

        using var payload = JsonDocument.Parse(await blockedResp.Content.ReadAsStringAsync());
        Assert.Equal("RATE_LIMIT_EXCEEDED", payload.RootElement.GetProperty("errorCode").GetString());
        Assert.False(string.IsNullOrWhiteSpace(payload.RootElement.GetProperty("correlationId").GetString()));
    }

    private WebApplicationFactory<Program> CreateFactory(int authStrictPermitLimit = 20)
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureStagingTestHost(fixture.ConnectionString);
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Security:RateLimiting:IsEnabled"] = "true",
                    ["Security:RateLimiting:WindowSeconds"] = "60",
                    ["Security:RateLimiting:AuthStrictPermitLimit"] = authStrictPermitLimit.ToString()
                });
            });
        });
    }
}
