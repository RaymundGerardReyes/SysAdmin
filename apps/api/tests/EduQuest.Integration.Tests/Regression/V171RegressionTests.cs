using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Identity.Users.Commands;
using EduQuest.Domain.Core.Employees;
using EduQuest.Domain.Identity.AccessControl;
using EduQuest.Domain.Identity.Users;
using EduQuest.Infrastructure.Persistence.Context;
using EduQuest.Infrastructure.Persistence.Governance;
using EduQuest.Integration.Tests.Fixtures;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace EduQuest.Integration.Tests.Regression;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class V171RegressionTests(PostgresTestFixture fixture)
{
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    [Fact]
    public void B1_DomainEventBase_ShouldPreserveEventIdAcrossJsonRoundTrip()
    {
        var original = new EmployeeStatusChangedDomainEvent(
            Guid.CreateVersion7(),
            "EMP-V171",
            "Active",
            "Terminated",
            RequiresOffboardingReview: true,
            Reason: "Contract ended",
            OccurredAtUtc: DateTimeOffset.UtcNow);

        var json = JsonSerializer.Serialize(original, WebJson);
        var deserialized = JsonSerializer.Deserialize<EmployeeStatusChangedDomainEvent>(json, WebJson);

        Assert.NotNull(deserialized);
        Assert.Equal(original.EventId, deserialized!.EventId);
    }

    [Fact]
    public async Task B2b_B3a_B4b_OpaqueCfSubject_CrossActorIdempotency_AndSafeRestoreGuard_ShouldHold()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var cfStub = new MultiActorCfJwtStub();

        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureStagingTestHost(fixture.ConnectionString);
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICloudflareAccessJwtValidator>();
                services.AddSingleton<ICloudflareAccessJwtValidator>(cfStub);
            });
        });

        Guid userAId;
        long userARv;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
            await db.Database.EnsureCreatedAsync();

            var wildcard = await db.Permissions.FirstOrDefaultAsync(p => p.Code == "*")
                ?? Permission.Create("*", "System", "Wildcard");
            if (db.Entry(wildcard).State == EntityState.Detached) db.Permissions.Add(wildcard);

            var userA = ApplicationUser.Create(UserBusinessId.Create($"USR-A{suffix}"), $"a-{suffix}@eduquest.internal", "Actor A");
            var userB = ApplicationUser.Create(UserBusinessId.Create($"USR-B{suffix}"), $"b-{suffix}@eduquest.internal", "Actor B");
            var role = Role.Create($"REG_{suffix}", "Regression Role", "Regression test role");
            var sessA = userA.IssueSession("127.0.0.1", "Test", TimeSpan.FromHours(1), DateTimeOffset.UtcNow);
            var sessB = userB.IssueSession("127.0.0.1", "Test", TimeSpan.FromHours(1), DateTimeOffset.UtcNow);

            db.ApplicationUsers.AddRange(userA, userB);
            db.Roles.Add(role);
            await db.SaveChangesAsync();

            db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = wildcard.Id });
            db.UserRoles.AddRange(
                new UserRole { ApplicationUserId = userA.Id, RoleId = role.Id, AssignedAtUtc = DateTimeOffset.UtcNow },
                new UserRole { ApplicationUserId = userB.Id, RoleId = role.Id, AssignedAtUtc = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();

            userAId = userA.Id;
            userARv = userA.RowVersion;

            // B3a: Opaque Cloudflare Access sub UUID (does NOT match DB Id/BusinessId/Email) paired with valid Email
            cfStub.Register("jwt-a", $"cf-opaque-sub-a-{suffix}", userA.NormalizedEmail, sessA.Id);
            cfStub.Register("jwt-b", $"cf-opaque-sub-b-{suffix}", userB.NormalizedEmail, sessB.Id);

            // B4b: SafeRestore applier must reject unsupported fields instead of silently returning true
            var applier = new ApplicationUserSafeRestoreApplier(db);
            var unsupportedApplied = await applier.ApplyRestoredFieldsAsync(
                userAId.ToString(),
                userARv,
                new Dictionary<string, string?> { ["Status"] = "\"Active\"" },
                CancellationToken.None);
            Assert.False(unsupportedApplied);
        }

        using var clientA = factory.CreateClient();
        clientA.DefaultRequestHeaders.Add("Cf-Access-Jwt-Assertion", "jwt-a");
        using var clientB = factory.CreateClient();
        clientB.DefaultRequestHeaders.Add("Cf-Access-Jwt-Assertion", "jwt-b");

        // B3a verification: both actors pass session validation despite opaque CF sub UUIDs
        Assert.Equal(HttpStatusCode.OK, (await clientA.GetAsync("/api/v1/identity/sessions/current")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await clientB.GetAsync("/api/v1/identity/sessions/current")).StatusCode);

        // B2b verification: identical Idempotency-Key across two actors must NOT replay/skip Actor B's sign-out
        var sharedKey = $"shared-signout-{Guid.NewGuid():N}";
        foreach (var client in new[] { clientA, clientB })
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/identity/sessions/current/sign-out");
            req.Headers.Add("Idempotency-Key", sharedKey);
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            var dto = await resp.Content.ReadFromJsonAsync<SignOutSessionDto>();
            Assert.True(dto!.Revoked);
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await clientA.GetAsync("/api/v1/identity/sessions/current")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await clientB.GetAsync("/api/v1/identity/sessions/current")).StatusCode);
    }

    private sealed class MultiActorCfJwtStub : ICloudflareAccessJwtValidator
    {
        private readonly Dictionary<string, (string Sub, string Email, Guid Sid)> _map = new(StringComparer.Ordinal);
        public void Register(string token, string sub, string email, Guid sid) => _map[token] = (sub, email, sid);
        public Task<CloudflareJwtValidationResult> ValidateAsync(string token, CancellationToken ct) =>
            Task.FromResult(_map.TryGetValue(token, out var v)
                ? new CloudflareJwtValidationResult(true, v.Sub, v.Email, v.Sid, [], [])
                : CloudflareJwtValidationResult.Invalid("CF_JWT_INVALID", "Unknown token."));
    }
}
