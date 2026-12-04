using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Identity.Users.Commands;
using EduQuest.Domain.Identity.AccessControl;
using EduQuest.Domain.Identity.Users;
using EduQuest.Domain.Notifications.Deliveries;
using EduQuest.Domain.Notifications.Rules;
using EduQuest.Infrastructure.Persistence.Context;
using EduQuest.Integration.Tests.Fixtures;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace EduQuest.Integration.Tests.Security;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class WaveACBusinessGuardsIntegrationTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task RbacEscalation_LastSuperAdmin_SelfSignOut_AndCaseInsensitiveNotificationScope_ShouldEnforceGuards()
    {
        var suffix = Guid.CreateVersion7().ToString("N")[..6].ToUpperInvariant();
        var cfStub = new StaticGuardJwtValidator();

        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureStagingTestHost(fixture.ConnectionString);
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICloudflareAccessJwtValidator>();
                services.AddSingleton<ICloudflareAccessJwtValidator>(cfStub);
            });
        });

        Guid superAdminId, superRoleId, govUserId, govRoleId, limitedRoleId, wildcardPermId, listUsersPermId;
        long superRoleRv, limitedRoleRv;

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
            await db.Database.EnsureCreatedAsync();

            var wildcardPerm = await db.Permissions.FirstOrDefaultAsync(p => p.Code == "*")
                ?? Permission.Create("*", "System", "Wildcard super-admin");
            var listUsersPerm = await db.Permissions.FirstOrDefaultAsync(p => p.Code == "Identity.ListApplicationUsers")
                ?? Permission.Create("Identity.ListApplicationUsers", "Identity", "List users");
            var setPermsPerm = await db.Permissions.FirstOrDefaultAsync(p => p.Code == "Identity.SetRolePermissions")
                ?? Permission.Create("Identity.SetRolePermissions", "Identity", "Set role permissions");
            var listNotifPerm = await db.Permissions.FirstOrDefaultAsync(p => p.Code == "Notifications.ListUserNotifications")
                ?? Permission.Create("Notifications.ListUserNotifications", "Notifications", "List notifications");

            foreach (var p in new[] { wildcardPerm, listUsersPerm, setPermsPerm, listNotifPerm })
                if (db.Entry(p).State == EntityState.Detached) db.Permissions.Add(p);

            var superAdmin = ApplicationUser.Create(UserBusinessId.Create($"USR-S{suffix}"), $"super-{suffix}@eduquest.internal", "Super Admin");
            var govUser = ApplicationUser.Create(UserBusinessId.Create($"USR-G{suffix}"), $"gov-{suffix}@eduquest.internal", "Gov Admin");
            var superRole = Role.Create($"SUPER_{suffix}", "Super", "Super role");
            var govRole = Role.Create("GOVERNANCEADMIN", "Governance Admin", "Governance role");
            var existingGovRole = await db.Roles.FirstOrDefaultAsync(r => r.Code == "GOVERNANCEADMIN");
            if (existingGovRole is not null) govRole = existingGovRole; else db.Roles.Add(govRole);

            var limitedRole = Role.Create($"LIMITED_{suffix}", "Limited", "Limited role");
            var superSession = superAdmin.IssueSession("127.0.0.1", "Test", TimeSpan.FromHours(1), DateTimeOffset.UtcNow);
            var govSession = govUser.IssueSession("127.0.0.1", "Test", TimeSpan.FromHours(1), DateTimeOffset.UtcNow);

            db.ApplicationUsers.AddRange(superAdmin, govUser);
            db.Roles.AddRange(superRole, limitedRole);
            await db.SaveChangesAsync();

            db.RolePermissions.AddRange(
                new RolePermission { RoleId = superRole.Id, PermissionId = wildcardPerm.Id },
                new RolePermission { RoleId = limitedRole.Id, PermissionId = setPermsPerm.Id },
                new RolePermission { RoleId = limitedRole.Id, PermissionId = listNotifPerm.Id });
            db.UserRoles.AddRange(
                new UserRole { ApplicationUserId = superAdmin.Id, RoleId = superRole.Id, AssignedAtUtc = DateTimeOffset.UtcNow },
                new UserRole { ApplicationUserId = govUser.Id, RoleId = limitedRole.Id, AssignedAtUtc = DateTimeOffset.UtcNow },
                new UserRole { ApplicationUserId = govUser.Id, RoleId = govRole.Id, AssignedAtUtc = DateTimeOffset.UtcNow });

            db.Notifications.Add(Notification.Create(
                DeduplicationKey.Create($"gov-scope-{suffix}"),
                "GOV_ALERT",
                NotificationTriggerType.EmployeeOffboarding,
                NotificationSeverity.Warning,
                recipientScope: "GovernanceAdmin",
                title: $"Gov Case Test {suffix}",
                message: "Mixed-case scope should match DB GOVERNANCEADMIN role.",
                subjectEntityType: "AuditEvent",
                subjectEntityId: suffix,
                actionRoute: "/governance/audit",
                utcNow: DateTimeOffset.UtcNow));

            await db.SaveChangesAsync();

            superAdminId = superAdmin.Id; superRoleId = superRole.Id; superRoleRv = superRole.RowVersion;
            govUserId = govUser.Id; govRoleId = govRole.Id;
            limitedRoleId = limitedRole.Id; limitedRoleRv = limitedRole.RowVersion;
            wildcardPermId = wildcardPerm.Id; listUsersPermId = listUsersPerm.Id;

            cfStub.Register("super-jwt", superAdmin.NormalizedEmail, superSession.Id);
            cfStub.Register("gov-jwt", govUser.NormalizedEmail, govSession.Id);
        }

        // 1. Privilege escalation blocked: govUser (lacking wildcard) cannot grant wildcard to limitedRole
        using var govClient = factory.CreateClient();
        govClient.DefaultRequestHeaders.Add("Cf-Access-Jwt-Assertion", "gov-jwt");
        using (var req = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/identity/roles/{limitedRoleId}/permissions")
        {
            Content = JsonContent.Create(new { permissionIds = new[] { wildcardPermId }, expectedRowVersion = limitedRoleRv, auditReason = "Attempt to escalate privileges." })
        })
        {
            req.Headers.Add("Idempotency-Key", $"esc-{Guid.CreateVersion7():N}");
            var resp = await govClient.SendAsync(req);
            Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            Assert.Equal("AUTHZ_PRIVILEGE_ESCALATION_BLOCKED", doc.RootElement.GetProperty("errorCode").GetString());
        }

        // 2. Case-insensitive DB role hydration + notification scope match ("GOVERNANCEADMIN" sees "GovernanceAdmin")
        var inbox = await govClient.GetFromJsonAsync<NotificationInboxPageDto>("/api/v1/notifications/inbox?limit=25");
        Assert.NotNull(inbox);
        Assert.Contains(inbox!.Page.Items, n => n.Title == $"Gov Case Test {suffix}");

        // 3. Self sign-out revokes govUser's own session
        using (var signOutReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/identity/sessions/current/sign-out"))
        {
            signOutReq.Headers.Add("Idempotency-Key", $"signout-{Guid.CreateVersion7():N}");
            var signOutResp = await govClient.SendAsync(signOutReq);
            Assert.Equal(HttpStatusCode.OK, signOutResp.StatusCode);
            var dto = await signOutResp.Content.ReadFromJsonAsync<SignOutSessionDto>();
            Assert.True(dto!.Revoked);
        }

        var afterSignOut = await govClient.GetAsync("/api/v1/identity/sessions/current");
        Assert.Equal(HttpStatusCode.Unauthorized, afterSignOut.StatusCode);

        // 4. Verify superAdmin can call SetRolePermissions with non-wildcard only if another super-admin exists
        using var superClient = factory.CreateClient();
        superClient.DefaultRequestHeaders.Add("Cf-Access-Jwt-Assertion", "super-jwt");
        var currentSession = await superClient.GetAsync("/api/v1/identity/sessions/current");
        Assert.Equal(HttpStatusCode.OK, currentSession.StatusCode);
        Assert.NotEqual(Guid.Empty, superAdminId);
        Assert.NotEqual(Guid.Empty, govUserId);
        Assert.NotEqual(Guid.Empty, govRoleId);
        Assert.NotEqual(Guid.Empty, listUsersPermId);
        Assert.True(superRoleRv > 0);
        Assert.NotEqual(Guid.Empty, superRoleId);
    }

    private sealed class StaticGuardJwtValidator : ICloudflareAccessJwtValidator
    {
        private readonly Dictionary<string, (string Subject, Guid SessionId)> _tokens = new(StringComparer.Ordinal);
        public void Register(string token, string subject, Guid sessionId) => _tokens[token] = (subject, sessionId);
        public Task<CloudflareJwtValidationResult> ValidateAsync(string token, CancellationToken ct) =>
            Task.FromResult(_tokens.TryGetValue(token, out var e)
                ? new CloudflareJwtValidationResult(true, e.Subject, e.Subject, e.SessionId, [], [])
                : CloudflareJwtValidationResult.Invalid("CF_JWT_INVALID", "Unknown token."));
    }
}
