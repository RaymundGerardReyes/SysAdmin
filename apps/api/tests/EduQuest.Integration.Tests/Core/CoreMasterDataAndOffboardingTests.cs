using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Core.Departments.Commands;
using EduQuest.Application.Features.Core.Employees.Commands;
using EduQuest.Application.Features.Governance.SafeRestore.Commands;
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

namespace EduQuest.Integration.Tests.Core;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class CoreMasterDataAndOffboardingTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task DepartmentEmployeeLifecycle_DuplicatePolicy_SafeRestore_AndOutboxOffboarding_ShouldWorkEndToEnd()
    {
        await using (var schemaCmd = fixture.DataSource.CreateCommand(
            "CREATE SCHEMA IF NOT EXISTS identity; CREATE SCHEMA IF NOT EXISTS governance; CREATE SCHEMA IF NOT EXISTS core;"))
        {
            await schemaCmd.ExecuteNonQueryAsync();
        }

        var cfStub = new StaticCoreAdminJwtValidator();
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Staging");
            builder.UseSetting("ConnectionStrings:EduQuestDb", fixture.ConnectionString);
            builder.UseSetting("Security:CloudflareAccess:RequireCloudflareJwt", "true");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICloudflareAccessJwtValidator>();
                services.AddSingleton<ICloudflareAccessJwtValidator>(cfStub);
            });
        });

        var suffix = Guid.CreateVersion7().ToString("N")[..6].ToUpperInvariant();
        Guid empUserSessionId;
        string empUserEmail;

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
            await db.Database.EnsureCreatedAsync();

            var admin = ApplicationUser.Create(UserBusinessId.Create($"USR-C{suffix}"), $"coreadmin-{suffix}@eduquest.internal", "Core Admin");
            var role = Role.Create($"COREADMIN_{suffix}", "Core Admin", "Full Core access");
            var wildcardPerm = await db.Permissions.FirstOrDefaultAsync(p => p.Code == "*")
                ?? Permission.Create("*", "Core", "Wildcard test permission");
            var adminSession = admin.IssueSession("127.0.0.1", "TestHarness", TimeSpan.FromHours(1), DateTimeOffset.UtcNow);

            db.ApplicationUsers.Add(admin);
            db.Roles.Add(role);
            if (db.Entry(wildcardPerm).State == EntityState.Detached)
            {
                db.Permissions.Add(wildcardPerm);
            }

            await db.SaveChangesAsync();

            db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = wildcardPerm.Id });
            db.UserRoles.Add(new UserRole { ApplicationUserId = admin.Id, RoleId = role.Id, AssignedAtUtc = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();

            cfStub.Register("core-admin-jwt", admin.NormalizedEmail, adminSession.Id);
        }

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Cf-Access-Jwt-Assertion", "core-admin-jwt");

        // 1. Create Department
        DepartmentCreatedDto dept;
        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/core/departments")
        {
            Content = JsonContent.Create(new
            {
                businessId = $"DEPT-{suffix}",
                name = $"Engineering {suffix}",
                description = "Platform Engineering",
                parentDepartmentId = (Guid?)null
            })
        })
        {
            req.Headers.Add("Idempotency-Key", $"dept-{Guid.CreateVersion7():N}");
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
            dept = (await resp.Content.ReadFromJsonAsync<DepartmentCreatedDto>())!;
        }

        // 2. Create Primary Employee (Clear)
        EmployeeCreatedDto emp1;
        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/core/employees")
        {
            Content = JsonContent.Create(new
            {
                businessId = $"EMP-1{suffix}",
                firstName = "Maria",
                middleName = (string?)null,
                lastName = $"Santos{suffix}",
                suffix = (string?)null,
                workEmail = $"maria.santos.{suffix}@eduquest.internal",
                departmentId = dept.Id,
                jobTitle = "Systems Engineer",
                startDate = "2026-01-15"
            })
        })
        {
            req.Headers.Add("Idempotency-Key", $"emp1-{Guid.CreateVersion7():N}");
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
            emp1 = (await resp.Content.ReadFromJsonAsync<EmployeeCreatedDto>())!;
            Assert.Equal(nameof(DuplicateReviewStatus.Clear), emp1.DuplicateReviewStatus);
        }

        // 3. Create Same-Name Person -> Flagged as PendingReview by DuplicatePersonDomainPolicy
        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/core/employees")
        {
            Content = JsonContent.Create(new
            {
                businessId = $"EMP-2{suffix}",
                firstName = "Maria",
                middleName = "Clara",
                lastName = $"Santos{suffix}",
                suffix = (string?)null,
                workEmail = $"maria.c.santos.{suffix}@eduquest.internal",
                departmentId = dept.Id,
                jobTitle = "QA Engineer",
                startDate = "2026-02-01"
            })
        })
        {
            req.Headers.Add("Idempotency-Key", $"emp2-{Guid.CreateVersion7():N}");
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
            var emp2 = (await resp.Content.ReadFromJsonAsync<EmployeeCreatedDto>())!;
            Assert.Equal(nameof(DuplicateReviewStatus.PendingReview), emp2.DuplicateReviewStatus);
            Assert.Equal(emp1.Id, emp2.PotentialDuplicateOfEmployeeId);
        }

        // 4. Create Employee with Duplicate WorkEmail -> 409 Conflict
        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/core/employees")
        {
            Content = JsonContent.Create(new
            {
                businessId = $"EMP-3{suffix}",
                firstName = "Another",
                middleName = (string?)null,
                lastName = "Person",
                suffix = (string?)null,
                workEmail = $"maria.santos.{suffix}@eduquest.internal",
                departmentId = dept.Id,
                jobTitle = "Analyst",
                startDate = "2026-02-10"
            })
        })
        {
            req.Headers.Add("Idempotency-Key", $"emp3-{Guid.CreateVersion7():N}");
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
        }

        // 5. Link ApplicationUser to Employee 1 + issue active session, verify Employee 360 profile
        using (var linkScope = factory.Services.CreateScope())
        {
            var db = linkScope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
            var empUser = ApplicationUser.Create(
                UserBusinessId.Create($"USR-E{suffix}"),
                $"maria.user.{suffix}@eduquest.internal",
                "Maria Santos",
                linkedEmployeeId: emp1.Id);
            var session = empUser.IssueSession("127.0.0.1", "TestHarness", TimeSpan.FromHours(1), DateTimeOffset.UtcNow);
            db.ApplicationUsers.Add(empUser);
            await db.SaveChangesAsync();

            empUserSessionId = session.Id;
            empUserEmail = empUser.NormalizedEmail;
            cfStub.Register("emp-user-jwt", empUserEmail, empUserSessionId);
        }

        var profile = await client.GetFromJsonAsync<Employee360ProfileDto>($"/api/v1/core/employees/{emp1.Id}/360");
        Assert.NotNull(profile);
        Assert.NotNull(profile.LinkedIdentityAccount);
        Assert.Equal(1, profile.LinkedIdentityAccount.ActiveSessionCount);

        // 6. Terminate Employee 1 -> Outbox -> Identity immediately revokes empUserSession
        using (var termReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/core/employees/{emp1.Id}/status")
        {
            Content = JsonContent.Create(new
            {
                newStatus = EmploymentStatus.Terminated,
                endDate = "2026-11-26",
                auditReason = "Voluntary offboarding completed with clearance.",
                expectedRowVersion = emp1.RowVersion
            })
        })
        {
            termReq.Headers.Add("Idempotency-Key", $"term-{Guid.CreateVersion7():N}");
            var termResp = await client.SendAsync(termReq);
            Assert.Equal(HttpStatusCode.OK, termResp.StatusCode);
        }

        // Process pending outbox events deterministically
        using (var outboxScope = factory.Services.CreateScope())
        {
            var processor = outboxScope.ServiceProvider.GetRequiredService<OutboxProcessor>();
            await processor.ProcessNextBatchAsync(batchSize: 50);
        }

        using (var checkScope = factory.Services.CreateScope())
        {
            var db = checkScope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
            var reloadedUser = await db.ApplicationUsers.AsNoTracking()
                .SingleAsync(u => u.LinkedEmployeeId == emp1.Id);
            Assert.Equal(LinkedEmploymentStanding.Terminated, reloadedUser.EmploymentStanding);
        }

        using (var revokedReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/identity/sessions/current"))
        {
            revokedReq.Headers.Remove("Cf-Access-Jwt-Assertion");
            revokedReq.Headers.Add("Cf-Access-Jwt-Assertion", "emp-user-jwt");
            revokedReq.Headers.Add("X-EduQuest-Session-Id", empUserSessionId.ToString());
            var revokedResp = await client.SendAsync(revokedReq);
            Assert.Equal(HttpStatusCode.Unauthorized, revokedResp.StatusCode);
        }

        // 7. Verify SafeRestore works on Department via DepartmentSafeRestoreApplier
        Guid deptV1Id;
        long currentDeptRowVersion;
        using (var verScope = factory.Services.CreateScope())
        {
            var db = verScope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
            var liveDept = await db.Departments.AsNoTracking().SingleAsync(d => d.Id == dept.Id);
            currentDeptRowVersion = liveDept.RowVersion;

            var nextVersion = (await db.RecordVersions.AsNoTracking()
                .Where(v => v.EntityType == nameof(EduQuest.Domain.Core.Departments.Department) && v.EntityId == dept.Id.ToString())
                .Select(v => (int?)v.VersionNumber)
                .MaxAsync() ?? 0) + 1;

            var v1 = EduQuest.Domain.Governance.SafeRestore.RecordVersion.Create(
                entityType: nameof(EduQuest.Domain.Core.Departments.Department),
                entityId: dept.Id.ToString(),
                versionNumber: nextVersion,
                entityRowVersion: 1,
                snapshotJson: $$"""{"Name":"Original Engineering {{suffix}}","Description":"Restored description"}""",
                sourceAuditEventId: Guid.CreateVersion7(),
                capturedByActorId: "test-seed",
                capturedAtUtc: DateTimeOffset.UtcNow.AddMinutes(-5));
            db.RecordVersions.Add(v1);
            await db.SaveChangesAsync();
            deptV1Id = v1.Id;
        }

        using (var restoreReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/governance/safe-restore/restore")
        {
            Content = JsonContent.Create(new
            {
                targetVersionId = deptV1Id,
                expectedLiveRowVersion = currentDeptRowVersion,
                fieldMask = new[] { "Name" },
                auditReason = "Restore original department name after typo."
            })
        })
        {
            restoreReq.Headers.Add("Idempotency-Key", $"dept-restore-{Guid.CreateVersion7():N}");
            var restoreResp = await client.SendAsync(restoreReq);
            Assert.Equal(HttpStatusCode.OK, restoreResp.StatusCode);

            var restoreResult = await restoreResp.Content.ReadFromJsonAsync<SafeRestoreResultDto>();
            Assert.NotNull(restoreResult);
            Assert.Contains("Name", restoreResult.RestoredFields);
        }
    }

    private sealed class StaticCoreAdminJwtValidator : ICloudflareAccessJwtValidator
    {
        private readonly Dictionary<string, (string Subject, Guid SessionId)> _tokens = new(StringComparer.Ordinal);

        public void Register(string token, string subject, Guid sessionId) =>
            _tokens[token] = (subject, sessionId);

        public Task<CloudflareJwtValidationResult> ValidateAsync(string token, CancellationToken ct) =>
            Task.FromResult(_tokens.TryGetValue(token, out var entry)
                ? new CloudflareJwtValidationResult(true, entry.Subject, entry.Subject, entry.SessionId, [], [])
                : CloudflareJwtValidationResult.Invalid("CF_JWT_INVALID", "Unknown token."));
    }
}
