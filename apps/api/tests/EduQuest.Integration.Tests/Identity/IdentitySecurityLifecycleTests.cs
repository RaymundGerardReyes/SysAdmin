using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Identity.ExternalAuth.Commands;
using EduQuest.Domain.Identity.AccessControl;
using EduQuest.Domain.Identity.Users;
using EduQuest.Infrastructure.Persistence.Context;
using EduQuest.Integration.Tests.Fixtures;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace EduQuest.Integration.Tests.Identity;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class IdentitySecurityLifecycleTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task HybridGoogleLogin_ImmutableSubjectBinding_AndImmediateEmergencyDisable_ShouldEnforceZeroTrustEndToEnd()
    {
        // Ensure identity schema exists in the ephemeral test container
        await using (var schemaCmd = fixture.DataSource.CreateCommand("CREATE SCHEMA IF NOT EXISTS identity;"))
        {
            await schemaCmd.ExecuteNonQueryAsync();
        }

        var stubGoogleValidator = new MapBackedGoogleOidcValidator();
        var stubCloudflareValidator = new MapBackedCloudflareJwtValidator();

        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Staging");
            builder.UseSetting("ConnectionStrings:EduQuestDb", fixture.ConnectionString);
            builder.UseSetting("Security:CloudflareAccess:RequireCloudflareJwt", "true");

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IGoogleOidcTokenValidator>();
                services.AddSingleton<IGoogleOidcTokenValidator>(stubGoogleValidator);

                services.RemoveAll<ICloudflareAccessJwtValidator>();
                services.AddSingleton<ICloudflareAccessJwtValidator>(stubCloudflareValidator);
            });
        });

        // Seed Admin (with EmergencyDisable permission) + Target Staff user
        Guid adminId;
        Guid staffId;
        Guid adminSessionId;

        using (var seedScope = factory.Services.CreateScope())
        {
            var db = seedScope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
            await db.Database.EnsureCreatedAsync();

            var suffix = Guid.CreateVersion7().ToString("N")[..6].ToUpperInvariant();
            var admin = ApplicationUser.Create(UserBusinessId.Create($"USR-A{suffix}"), $"admin-{suffix}@eduquest.internal", "Sec Admin");
            var staff = ApplicationUser.Create(UserBusinessId.Create($"USR-S{suffix}"), $"staff-{suffix}@eduquest.internal", "Staff User");

            var role = Role.Create($"SECADMIN_{suffix}", "Security Admin", "Emergency response role");
            var disablePerm = Permission.Create("Identity.EmergencyDisableUser", "Identity", "Emergency disable user");
            var adminSession = admin.IssueSession("127.0.0.1", "TestHarness", TimeSpan.FromHours(1), DateTimeOffset.UtcNow);

            db.ApplicationUsers.AddRange(admin, staff);
            db.Roles.Add(role);
            if (!await db.Permissions.AnyAsync(p => p.Code == disablePerm.Code))
            {
                db.Permissions.Add(disablePerm);
            }
            else
            {
                disablePerm = await db.Permissions.FirstAsync(p => p.Code == disablePerm.Code);
            }

            await db.SaveChangesAsync();

            db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = disablePerm.Id });
            db.UserRoles.Add(new UserRole { ApplicationUserId = admin.Id, RoleId = role.Id, AssignedAtUtc = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();

            adminId = admin.Id;
            staffId = staff.Id;
            adminSessionId = adminSession.Id;

            stubGoogleValidator.Register("google-token-legit", staff.NormalizedEmail, $"google-sub-legit-{suffix}");
            stubGoogleValidator.Register("google-token-hijack", staff.NormalizedEmail, $"google-sub-hijack-{suffix}");
            stubCloudflareValidator.Register("cf-staff-jwt", staff.NormalizedEmail, staff.NormalizedEmail);
            stubCloudflareValidator.Register("cf-admin-jwt", admin.NormalizedEmail, admin.NormalizedEmail, adminSessionId);
        }

        using var client = factory.CreateClient();

        // 1. First-login bind succeeds and issues an active ApplicationSession
        using var bindReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/google/bind-first-login")
        {
            Content = JsonContent.Create(new { idToken = "google-token-legit" })
        };
        bindReq.Headers.Add("Cf-Access-Jwt-Assertion", "cf-staff-jwt");
        bindReq.Headers.Add("Idempotency-Key", $"bind-{Guid.CreateVersion7():N}");

        var bindResp = await client.SendAsync(bindReq);
        Assert.Equal(HttpStatusCode.OK, bindResp.StatusCode);

        var sessionDto = await bindResp.Content.ReadFromJsonAsync<GoogleLoginSessionDto>();
        Assert.NotNull(sessionDto);
        Assert.True(sessionDto.WasFirstTimeBind);

        // 2. Account takeover attempt with DIFFERENT Google 'sub' is blocked by ImmutableGoogleSubjectBindingRule (422)
        using var hijackReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/google/bind-first-login")
        {
            Content = JsonContent.Create(new { idToken = "google-token-hijack" })
        };
        hijackReq.Headers.Add("Cf-Access-Jwt-Assertion", "cf-staff-jwt");
        hijackReq.Headers.Add("Idempotency-Key", $"hijack-{Guid.CreateVersion7():N}");

        var hijackResp = await client.SendAsync(hijackReq);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, hijackResp.StatusCode);
        using (var hijackJson = JsonDocument.Parse(await hijackResp.Content.ReadAsStringAsync()))
        {
            Assert.Equal("GOOGLE_SUBJECT_IMMUTABLE_CONFLICT", hijackJson.RootElement.GetProperty("errorCode").GetString());
        }

        // 3. Verify staff session works on GET /api/v1/identity/sessions/current
        using var beforeDisableReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/identity/sessions/current");
        beforeDisableReq.Headers.Add("Cf-Access-Jwt-Assertion", "cf-staff-jwt");
        beforeDisableReq.Headers.Add("X-EduQuest-Session-Id", sessionDto.SessionId.ToString());

        var beforeDisableResp = await client.SendAsync(beforeDisableReq);
        Assert.Equal(HttpStatusCode.OK, beforeDisableResp.StatusCode);

        // 4. Admin executes EmergencyDisableUser -> revokes sessions + emits UserSessionsRevokedDomainEvent to outbox
        using var disableReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/identity/users/{staffId}/emergency-disable")
        {
            Content = JsonContent.Create(new { auditReason = "Suspected credential compromise during incident drill." })
        };
        disableReq.Headers.Add("Cf-Access-Jwt-Assertion", "cf-admin-jwt");
        disableReq.Headers.Add("Idempotency-Key", $"disable-{Guid.CreateVersion7():N}");

        var disableResp = await client.SendAsync(disableReq);
        Assert.Equal(HttpStatusCode.OK, disableResp.StatusCode);

        // Verify outbox event was persisted atomically in outbox.outbox_messages
        await using (var outboxCmd = fixture.DataSource.CreateCommand(
            "SELECT COUNT(*) FROM outbox.outbox_messages WHERE event_type LIKE '%UserSessionsRevokedDomainEvent%';"))
        {
            var count = (long)(await outboxCmd.ExecuteScalarAsync())!;
            Assert.True(count >= 1, "Expected UserSessionsRevokedDomainEvent in outbox.outbox_messages.");
        }

        // 5. Staff's VERY NEXT request with the previously valid JWT + SessionId fails immediately with 401
        using var afterDisableReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/identity/sessions/current");
        afterDisableReq.Headers.Add("Cf-Access-Jwt-Assertion", "cf-staff-jwt");
        afterDisableReq.Headers.Add("X-EduQuest-Session-Id", sessionDto.SessionId.ToString());

        var afterDisableResp = await client.SendAsync(afterDisableReq);
        Assert.Equal(HttpStatusCode.Unauthorized, afterDisableResp.StatusCode);

        using var revokedJson = JsonDocument.Parse(await afterDisableResp.Content.ReadAsStringAsync());
        Assert.Equal("USER_EMERGENCY_DISABLED", revokedJson.RootElement.GetProperty("errorCode").GetString());

        _ = adminId;
    }

    private sealed class MapBackedGoogleOidcValidator : IGoogleOidcTokenValidator
    {
        private readonly Dictionary<string, (string Email, string Sub)> _tokens = new(StringComparer.Ordinal);

        public void Register(string token, string email, string sub) => _tokens[token] = (email, sub);

        public Task<GoogleOidcClaims> ValidateIdTokenAsync(string idToken, CancellationToken ct) =>
            Task.FromResult(_tokens.TryGetValue(idToken, out var entry)
                ? new GoogleOidcClaims(true, entry.Sub, entry.Email, EmailVerified: true, DisplayName: "Test User")
                : GoogleOidcClaims.Invalid("GOOGLE_OIDC_INVALID", "Unknown stub Google token."));
    }

    private sealed class MapBackedCloudflareJwtValidator : ICloudflareAccessJwtValidator
    {
        private readonly Dictionary<string, (string Sub, string Email, Guid? SessionId)> _tokens = new(StringComparer.Ordinal);

        public void Register(string token, string sub, string email, Guid? sessionId = null) =>
            _tokens[token] = (sub, email, sessionId);

        public Task<CloudflareJwtValidationResult> ValidateAsync(string token, CancellationToken ct) =>
            Task.FromResult(_tokens.TryGetValue(token, out var entry)
                ? new CloudflareJwtValidationResult(true, entry.Sub, entry.Email, entry.SessionId, [], [])
                : CloudflareJwtValidationResult.Invalid("CF_JWT_INVALID", "Unknown stub Cloudflare JWT."));
    }
}
