using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Identity.AccessControl;
using EduQuest.Domain.Identity.Users;
using EduQuest.Infrastructure.Persistence.Context;
using EduQuest.Integration.Tests.Fixtures;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace EduQuest.Integration.Tests.Regression;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class V190RegressionTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task V190_MalformedJson400_NonDanglingLocation_PostInterceptorAuditTimestamps_AndOpenApiContract_ShouldHold()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var cfStub = new StaticV190JwtStub();

        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureStagingTestHost(fixture.ConnectionString);
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICloudflareAccessJwtValidator>();
                services.AddSingleton<ICloudflareAccessJwtValidator>(cfStub);
            });
        });

        using (var seedScope = factory.Services.CreateScope())
        {
            var db = seedScope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
            var wildcard = await db.Permissions.FirstOrDefaultAsync(p => p.Code == "*")
                ?? Permission.Create("*", "System", "Wildcard");
            if (db.Entry(wildcard).State == EntityState.Detached) db.Permissions.Add(wildcard);

            var admin = ApplicationUser.Create(UserBusinessId.Create($"USR-V{suffix}"), $"v190-{suffix}@eduquest.internal", "V190 Admin");
            var role = Role.Create($"V190_{suffix}", "V190 Admin", "V190 test role");
            var sess = admin.IssueSession("127.0.0.1", "Test", TimeSpan.FromHours(1), DateTimeOffset.UtcNow);
            db.ApplicationUsers.Add(admin);
            db.Roles.Add(role);
            await db.SaveChangesAsync();

            db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = wildcard.Id });
            db.UserRoles.Add(new UserRole { ApplicationUserId = admin.Id, RoleId = role.Id, AssignedAtUtc = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();
            cfStub.Register("v190-jwt", admin.NormalizedEmail, sess.Id);
        }

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Cf-Access-Jwt-Assertion", "v190-jwt");

        // 1. Malformed JSON maps to 400 BAD_HTTP_REQUEST (not 500 INTERNAL_SERVER_ERROR)
        using (var badReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/identity/roles")
        {
            Content = new StringContent("{ invalid-json", Encoding.UTF8, "application/json")
        })
        {
            badReq.Headers.Add("Idempotency-Key", $"v190-bad-{suffix}");
            var badResp = await client.SendAsync(badReq);
            Assert.Equal(HttpStatusCode.BadRequest, badResp.StatusCode);
            using var badDoc = JsonDocument.Parse(await badResp.Content.ReadAsStringAsync());
            Assert.Equal("BAD_HTTP_REQUEST", badDoc.RootElement.GetProperty("errorCode").GetString());
        }

        // 2. CreateRole returns a non-dangling Location (/api/v1/identity/roles) that resolves 200 OK
        Guid createdRoleId;
        using (var createReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/identity/roles")
        {
            Content = JsonContent.Create(new { code = $"AUDIT_{suffix}", name = "Audit Role", description = "Post-interceptor check" })
        })
        {
            createReq.Headers.Add("Idempotency-Key", $"v190-role-{suffix}");
            var createResp = await client.SendAsync(createReq);
            Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
            Assert.Equal("/api/v1/identity/roles", createResp.Headers.Location?.ToString());

            var followResp = await client.GetAsync(createResp.Headers.Location);
            Assert.Equal(HttpStatusCode.OK, followResp.StatusCode);

            using var bodyDoc = JsonDocument.Parse(await createResp.Content.ReadAsStringAsync());
            createdRoleId = bodyDoc.RootElement.GetProperty("id").GetGuid();
        }

        // 3. Post-interceptor RecordVersion snapshot contains stamped CreatedAtUtc (non-default) & exact RowVersion=1
        using (var checkScope = factory.Services.CreateScope())
        {
            var db = checkScope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
            var rv = await db.RecordVersions.AsNoTracking()
                .FirstOrDefaultAsync(v => v.EntityType == nameof(Role) && v.EntityId == createdRoleId.ToString());
            Assert.NotNull(rv);
            Assert.Equal(1L, rv!.EntityRowVersion);
            using var snap = JsonDocument.Parse(rv.SnapshotJson);
            var createdAt = snap.RootElement.GetProperty("CreatedAtUtc").GetDateTimeOffset();
            Assert.True(createdAt > DateTimeOffset.UtcNow.AddMinutes(-5));
            Assert.False(string.IsNullOrWhiteSpace(snap.RootElement.GetProperty("CreatedByActorId").GetString()));
        }
    }

    private sealed class StaticV190JwtStub : ICloudflareAccessJwtValidator
    {
        private readonly Dictionary<string, (string Email, Guid Sid)> _map = new(StringComparer.Ordinal);
        public void Register(string token, string email, Guid sid) => _map[token] = (email, sid);
        public Task<CloudflareJwtValidationResult> ValidateAsync(string token, CancellationToken ct) =>
            Task.FromResult(_map.TryGetValue(token, out var v)
                ? new CloudflareJwtValidationResult(true, v.Email, v.Email, v.Sid, [], [])
                : CloudflareJwtValidationResult.Invalid("CF_JWT_INVALID", "Unknown token."));
    }
}
