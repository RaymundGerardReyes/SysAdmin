using System.Net;
using System.Net.Http.Json;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Features.Core.Departments.Commands;
using EduQuest.Application.Features.Core.Employees.Commands;
using EduQuest.Application.Features.Governance.SafeRestore.Commands;
using EduQuest.Domain.Core.Employees;
using EduQuest.Domain.Identity.Users;
using EduQuest.Infrastructure.Persistence.Context;
using EduQuest.Infrastructure.Persistence.Outbox;
using EduQuest.Integration.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EduQuest.Integration.Tests.Core;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class CoreMasterDataAndOffboardingTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task DepartmentEmployeeLifecycle_DuplicatePolicy_SafeRestore_AndOutboxOffboarding_ShouldWorkEndToEnd()
    {
        var suffix = Guid.CreateVersion7().ToString("N")[..6].ToUpperInvariant();
        var (factory, cfStub) = await CoreTestHelpers.CreateFactoryWithAdminAsync(fixture, suffix);
        await using var _ = factory;

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Cf-Access-Jwt-Assertion", "core-admin-jwt");

        // 1. Create Department
        var deptResp = await CoreTestHelpers.PostIdempotentAsync(client, "/api/v1/core/departments", "dept", new
        {
            businessId = $"DEPT-{suffix}",
            name = $"Engineering {suffix}",
            description = "Platform Engineering",
            parentDepartmentId = (Guid?)null
        });
        Assert.Equal(HttpStatusCode.Created, deptResp.StatusCode);
        var dept = (await deptResp.Content.ReadFromJsonAsync<DepartmentCreatedDto>())!;

        // 2. Create Primary Employee (Clear)
        var emp1Resp = await CoreTestHelpers.PostIdempotentAsync(client, "/api/v1/core/employees", "emp1", new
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
        });
        Assert.Equal(HttpStatusCode.Created, emp1Resp.StatusCode);
        var emp1 = (await emp1Resp.Content.ReadFromJsonAsync<EmployeeCreatedDto>())!;
        Assert.Equal(nameof(DuplicateReviewStatus.Clear), emp1.DuplicateReviewStatus);

        // 3. Create Same-Name Person -> Flagged as PendingReview by DuplicatePersonDomainPolicy
        var emp2Resp = await CoreTestHelpers.PostIdempotentAsync(client, "/api/v1/core/employees", "emp2", new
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
        });
        Assert.Equal(HttpStatusCode.Created, emp2Resp.StatusCode);
        var emp2 = (await emp2Resp.Content.ReadFromJsonAsync<EmployeeCreatedDto>())!;
        Assert.Equal(nameof(DuplicateReviewStatus.PendingReview), emp2.DuplicateReviewStatus);
        Assert.Equal(emp1.Id, emp2.PotentialDuplicateOfEmployeeId);

        // 4. Create Employee with Duplicate WorkEmail -> 409 Conflict
        var emp3Resp = await CoreTestHelpers.PostIdempotentAsync(client, "/api/v1/core/employees", "emp3", new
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
        });
        Assert.Equal(HttpStatusCode.Conflict, emp3Resp.StatusCode);

        // 5. Link ApplicationUser to Employee 1 + issue active session, verify Employee 360 profile
        Guid empUserSessionId;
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
            cfStub.Register("emp-user-jwt", empUser.NormalizedEmail, empUserSessionId);
        }

        var profile = await client.GetFromJsonAsync<Employee360ProfileDto>($"/api/v1/core/employees/{emp1.Id}/360");
        Assert.NotNull(profile?.LinkedIdentityAccount);
        Assert.Equal(1, profile!.LinkedIdentityAccount!.ActiveSessionCount);

        // 6. Terminate Employee 1 -> Outbox -> Identity immediately revokes empUserSession
        var termResp = await CoreTestHelpers.PostIdempotentAsync(client, $"/api/v1/core/employees/{emp1.Id}/status", "term", new
        {
            newStatus = EmploymentStatus.Terminated,
            endDate = "2026-11-26",
            auditReason = "Voluntary offboarding completed with clearance.",
            expectedRowVersion = emp1.RowVersion
        });
        Assert.Equal(HttpStatusCode.OK, termResp.StatusCode);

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

        var restoreResp = await CoreTestHelpers.PostIdempotentAsync(client, "/api/v1/governance/safe-restore/restore", "dept-restore", new
        {
            targetVersionId = deptV1Id,
            expectedLiveRowVersion = currentDeptRowVersion,
            fieldMask = new[] { "Name" },
            auditReason = "Restore original department name after typo."
        });
        Assert.Equal(HttpStatusCode.OK, restoreResp.StatusCode);
        var restoreResult = await restoreResp.Content.ReadFromJsonAsync<SafeRestoreResultDto>();
        Assert.NotNull(restoreResult);
        Assert.Contains("Name", restoreResult!.RestoredFields);
    }
}
