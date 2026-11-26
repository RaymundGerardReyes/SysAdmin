using System.Net;
using System.Text.Json;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Infrastructure.Observability;
using EduQuest.Integration.Tests.Fixtures;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace EduQuest.Integration.Tests.Edge;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class ApiEdgeMiddlewareIntegrationTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task HealthLiveAndReady_ShouldReturn200_AndEchoValidCorrelationId()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        const string inboundCorrelationId = "corr-slice0-probe-12345";
        using var liveReq = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        liveReq.Headers.Add(CorrelationIdMiddleware.HeaderName, inboundCorrelationId);

        var liveResp = await client.SendAsync(liveReq);
        Assert.Equal(HttpStatusCode.OK, liveResp.StatusCode);
        Assert.Equal(inboundCorrelationId, liveResp.Headers.GetValues(CorrelationIdMiddleware.HeaderName).Single());

        using (var liveJson = JsonDocument.Parse(await liveResp.Content.ReadAsStringAsync()))
        {
            var root = liveJson.RootElement;
            Assert.Equal("Healthy", root.GetProperty("status").GetString());
            Assert.Equal(EduQuest.Api.Extensions.BuildVersionInfo.Current.Version, root.GetProperty("version").GetString());
            Assert.Equal(EduQuest.Api.Extensions.BuildVersionInfo.Current.CommitSha, root.GetProperty("commitSha").GetString());
            Assert.Equal(EduQuest.Api.Extensions.BuildVersionInfo.Current.InformationalVersion, root.GetProperty("informationalVersion").GetString());
        }

        var readyResp = await client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.OK, readyResp.StatusCode);
    }

    [Fact]
    public async Task ProtectedRoute_WithoutCloudflareJwt_ShouldFailClosedWith401ProblemDetails()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/sessions/current");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("CF_JWT_MISSING", payload.RootElement.GetProperty("errorCode").GetString());
        Assert.False(string.IsNullOrWhiteSpace(payload.RootElement.GetProperty("correlationId").GetString()));
    }

    [Fact]
    public async Task ProtectedRoute_WithValidJwtButRevokedSession_ShouldReturn401BeforeRouting()
    {
        await using var factory = CreateFactory(
            jwtValidator: new ValidStubJwtValidator(),
            revocationChecker: new RevokedStubSessionChecker());
        using var client = factory.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/sessions/current");
        request.Headers.Add("Cf-Access-Jwt-Assertion", "valid-stub-token");

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var payload = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("EMERGENCY_DISABLED", payload.RootElement.GetProperty("errorCode").GetString());
    }

    private WebApplicationFactory<Program> CreateFactory(
        ICloudflareAccessJwtValidator? jwtValidator = null,
        ISessionRevocationChecker? revocationChecker = null)
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Staging");
            builder.UseSetting("ConnectionStrings:EduQuestDb", fixture.ConnectionString);
            builder.UseSetting("Security:CloudflareAccess:RequireCloudflareJwt", "true");

            builder.ConfigureServices(services =>
            {
                if (jwtValidator is not null)
                {
                    services.RemoveAll<ICloudflareAccessJwtValidator>();
                    services.AddSingleton(jwtValidator);
                }

                if (revocationChecker is not null)
                {
                    services.RemoveAll<ISessionRevocationChecker>();
                    services.AddScoped(_ => revocationChecker);
                }
            });
        });
    }

    private sealed class ValidStubJwtValidator : ICloudflareAccessJwtValidator
    {
        public Task<CloudflareJwtValidationResult> ValidateAsync(string token, CancellationToken ct) =>
            Task.FromResult(new CloudflareJwtValidationResult(
                IsValid: true,
                Subject: "usr-disabled-01",
                Email: "disabled@eduquest.internal",
                SessionId: Guid.CreateVersion7(),
                Roles: ["Staff"],
                Permissions: []));
    }

    private sealed class RevokedStubSessionChecker : ISessionRevocationChecker
    {
        public Task<SessionRevocationCheckResult> CheckAsync(
            string actorId,
            Guid? sessionId,
            CancellationToken ct) =>
            Task.FromResult(SessionRevocationCheckResult.Revoked(
                "EMERGENCY_DISABLED",
                "User account was emergency-disabled."));
    }
}
