using System.Net;
using System.Net.Http.Json;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Billing.Subscriptions.Commands.CreateSubscription;
using EduQuest.Application.Features.Billing.Subscriptions.Commands.UpdateVerifiedNextDue;
using EduQuest.Application.Features.Core.Departments.Commands;
using EduQuest.Application.Features.Core.Employees.Commands;
using EduQuest.Application.Features.Access.Services.Commands.CreateService;
using EduQuest.Application.Features.Notifications.Deliveries.Commands.EvaluateFutureDueNotifications;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Core.Employees;
using EduQuest.Domain.Identity.AccessControl;
using EduQuest.Domain.Identity.Users;
using EduQuest.Infrastructure.Persistence.Context;
using EduQuest.Infrastructure.Persistence.Outbox;
using EduQuest.Integration.Tests.Fixtures;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace EduQuest.Integration.Tests.NotificationsReporting;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class NotificationsAndSearchIntegrationTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task OutboxNotificationDedup_DueSoonSweep_AndRbacScopedRankedSearch_ShouldPreventUnauthorizedLeakage()
    {
        var jwtStub = new MultiActorJwtValidator();
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Staging");
            builder.UseSetting("ConnectionStrings:EduQuestDb", fixture.ConnectionString);
            builder.UseSetting("Security:CloudflareAccess:RequireCloudflareJwt", "true");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICloudflareAccessJwtValidator>();
                services.AddSingleton<ICloudflareAccessJwtValidator>(jwtStub);
            });
        });

        var suffix = Guid.CreateVersion7().ToString("N")[..6].ToUpperInvariant();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EduQuestDbContext>();

            var admin = ApplicationUser.Create(UserBusinessId.Create($"USR-N{suffix}"), $"notifadmin-{suffix}@eduquest.internal", "Notif Admin");
            var restricted = ApplicationUser.Create(UserBusinessId.Create($"USR-R{suffix}"), $"restricted-{suffix}@eduquest.internal", "Search Only Core");

            var adminRole = Role.Create($"NADMIN_{suffix}", "Notif Admin", "All permissions");
            var coreReaderRole = Role.Create($"COREREAD_{suffix}", "Core Reader", "Can read employees + search only");

            var wildcard = await db.Permissions.FirstOrDefaultAsync(p => p.Code == "*")
                ?? Permission.Create("*", "System", "Wildcard");
            var listEmpPerm = await db.Permissions.FirstOrDefaultAsync(p => p.Code == "Core.ListEmployees")
                ?? Permission.Create("Core.ListEmployees", "Core", "List employees");
            var searchPerm = await db.Permissions.FirstOrDefaultAsync(p => p.Code == "Reporting.ExecuteAuthorizedRankedSearch")
                ?? Permission.Create("Reporting.ExecuteAuthorizedRankedSearch", "Reporting", "Execute search");

            var adminSess = admin.IssueSession("127.0.0.1", "Test", TimeSpan.FromHours(1), DateTimeOffset.UtcNow);
            var restSess = restricted.IssueSession("127.0.0.1", "Test", TimeSpan.FromHours(1), DateTimeOffset.UtcNow);

            db.ApplicationUsers.AddRange(admin, restricted);
            db.Roles.AddRange(adminRole, coreReaderRole);
            if (db.Entry(wildcard).State == EntityState.Detached) db.Permissions.Add(wildcard);
            if (db.Entry(listEmpPerm).State == EntityState.Detached) db.Permissions.Add(listEmpPerm);
            if (db.Entry(searchPerm).State == EntityState.Detached) db.Permissions.Add(searchPerm);
            await db.SaveChangesAsync();

            db.RolePermissions.AddRange(
                new RolePermission { RoleId = adminRole.Id, PermissionId = wildcard.Id },
                new RolePermission { RoleId = coreReaderRole.Id, PermissionId = listEmpPerm.Id },
                new RolePermission { RoleId = coreReaderRole.Id, PermissionId = searchPerm.Id });
            db.UserRoles.AddRange(
                new UserRole { ApplicationUserId = admin.Id, RoleId = adminRole.Id, AssignedAtUtc = DateTimeOffset.UtcNow },
                new UserRole { ApplicationUserId = restricted.Id, RoleId = coreReaderRole.Id, AssignedAtUtc = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();

            jwtStub.Register("admin-jwt", admin.NormalizedEmail, adminSess.Id);
            jwtStub.Register("restricted-jwt", restricted.NormalizedEmail, restSess.Id);
        }

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Cf-Access-Jwt-Assertion", "admin-jwt");

        // 1. Create Department, Employee, Service, and Due-Soon Subscription matching search keyword
        var uniqueKeyword = $"Quantum{suffix}";
        DepartmentCreatedDto dept;
        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/core/departments")
        {
            Content = JsonContent.Create(new { businessId = $"DEPT-N{suffix}"[..16], name = $"Dept {suffix}", description = "Ops", parentDepartmentId = (Guid?)null })
        })
        {
            req.Headers.Add("Idempotency-Key", $"n-dept-{Guid.CreateVersion7():N}");
            dept = (await (await client.SendAsync(req)).Content.ReadFromJsonAsync<DepartmentCreatedDto>())!;
        }

        EmployeeCreatedDto emp;
        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/core/employees")
        {
            Content = JsonContent.Create(new
            {
                businessId = $"EMP-N{suffix}"[..16],
                firstName = uniqueKeyword,
                middleName = (string?)null,
                lastName = "Engineer",
                suffix = (string?)null,
                workEmail = $"quantum.{suffix}@eduquest.internal",
                departmentId = dept.Id,
                jobTitle = "Staff Engineer",
                startDate = "2026-01-01"
            })
        })
        {
            req.Headers.Add("Idempotency-Key", $"n-emp-{Guid.CreateVersion7():N}");
            emp = (await (await client.SendAsync(req)).Content.ReadFromJsonAsync<EmployeeCreatedDto>())!;
        }

        ServiceCreatedDto svc;
        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/access/services")
        {
            Content = JsonContent.Create(new { businessId = $"SVC-N{suffix}"[..16], name = $"{uniqueKeyword} Cloud", category = "Infra", providerVendor = "CloudCo", portalUrl = (string?)null, notes = (string?)null })
        })
        {
            req.Headers.Add("Idempotency-Key", $"n-svc-{Guid.CreateVersion7():N}");
            svc = (await (await client.SendAsync(req)).Content.ReadFromJsonAsync<ServiceCreatedDto>())!;
        }

        SubscriptionCreatedDto sub;
        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/billing/subscriptions")
        {
            Content = JsonContent.Create(new { businessId = $"SUB-N{suffix}"[..16], serviceId = svc.Id, planName = $"{uniqueKeyword} Enterprise Plan", cycle = BillingCycle.Monthly, expectedAmount = 9900m, currencyCode = "PHP" })
        })
        {
            req.Headers.Add("Idempotency-Key", $"n-sub-{Guid.CreateVersion7():N}");
            sub = (await (await client.SendAsync(req)).Content.ReadFromJsonAsync<SubscriptionCreatedDto>())!;
        }

        using (var req = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/billing/subscriptions/{sub.Id}/verify-due")
        {
            Content = JsonContent.Create(new { verifiedNextDueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)).ToString("yyyy-MM-dd"), verificationStatus = BillingVerificationStatus.Verified, verificationNotes = "Verified", expectedRowVersion = sub.RowVersion })
        })
        {
            req.Headers.Add("Idempotency-Key", $"n-ver-{Guid.CreateVersion7():N}");
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        }

        // 2. Process Outbox + Evaluate Future Due Sweep TWICE -> verify deduplication!
        using (var outboxScope = factory.Services.CreateScope())
        {
            await outboxScope.ServiceProvider.GetRequiredService<OutboxProcessor>().ProcessNextBatchAsync(50);
        }

        for (var i = 0; i < 2; i++)
        {
            using var sweepReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/notifications/evaluate-due");
            sweepReq.Headers.Add("Idempotency-Key", $"n-sweep-{i}-{Guid.CreateVersion7():N}");
            var sweepResp = await client.SendAsync(sweepReq);
            Assert.Equal(HttpStatusCode.OK, sweepResp.StatusCode);
            var sweepDto = (await sweepResp.Content.ReadFromJsonAsync<FutureDueSweepResultDto>())!;
            if (i == 1)
            {
                Assert.True(sweepDto.DeduplicatedSkips >= 1);
            }
        }

        var inbox = await client.GetFromJsonAsync<NotificationInboxPageDto>("/api/v1/notifications?unreadOnly=true");
        Assert.NotNull(inbox);
        Assert.True(inbox!.UnreadCount >= 1);

        // 3. Admin searches uniqueKeyword -> sees Employee, Service, AND Subscription
        var adminSearch = await client.GetFromJsonAsync<RankedSearchResultDto>($"/api/v1/reporting/search?q={uniqueKeyword}");
        Assert.NotNull(adminSearch);
        Assert.Contains(adminSearch!.Hits, h => h.EntityType == "Employee");
        Assert.Contains(adminSearch.Hits, h => h.EntityType == "Service");
        Assert.Contains(adminSearch.Hits, h => h.EntityType == "Subscription");

        // 4. Restricted actor (Core.ListEmployees ONLY) searches uniqueKeyword -> sees Employee ONLY, ZERO Service/Subscription leakage!
        using var restrictedReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/reporting/search?q={uniqueKeyword}");
        restrictedReq.Headers.Remove("Cf-Access-Jwt-Assertion");
        restrictedReq.Headers.Add("Cf-Access-Jwt-Assertion", "restricted-jwt");
        var restrictedResp = await client.SendAsync(restrictedReq);
        Assert.Equal(HttpStatusCode.OK, restrictedResp.StatusCode);

        var restrictedSearch = (await restrictedResp.Content.ReadFromJsonAsync<RankedSearchResultDto>())!;
        Assert.Single(restrictedSearch.Hits);
        Assert.Equal("Employee", restrictedSearch.Hits[0].EntityType);
        Assert.Equal(emp.Id.ToString(), restrictedSearch.Hits[0].EntityId);
    }

    private sealed class MultiActorJwtValidator : ICloudflareAccessJwtValidator
    {
        private readonly Dictionary<string, (string Subject, Guid SessionId)> _map = new(StringComparer.Ordinal);
        public void Register(string token, string subject, Guid sessionId) => _map[token] = (subject, sessionId);
        public Task<CloudflareJwtValidationResult> ValidateAsync(string token, CancellationToken ct) =>
            Task.FromResult(_map.TryGetValue(token, out var v)
                ? new CloudflareJwtValidationResult(true, v.Subject, v.Subject, v.SessionId, [], [])
                : CloudflareJwtValidationResult.Invalid("CF_JWT_INVALID", "Invalid token."));
    }
}
