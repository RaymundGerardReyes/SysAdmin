using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Governance.SafeRestore.Commands;
using EduQuest.Application.Features.Governance.SafeRestore.Queries;
using EduQuest.Application.Features.Governance.SectionVisibility.Commands;
using EduQuest.Domain.Governance.Audit;
using EduQuest.Domain.Governance.SafeRestore;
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

namespace EduQuest.Integration.Tests.Governance;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class GovernanceBackboneIntegrationTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task SectionVisibilityHierarchy_AuditRedaction_AndSafeRestore_ShouldWorkAtomicallyEndToEnd()
    {
        await using (var schemaCmd = fixture.DataSource.CreateCommand(
            "CREATE SCHEMA IF NOT EXISTS identity; CREATE SCHEMA IF NOT EXISTS governance;"))
        {
            await schemaCmd.ExecuteNonQueryAsync();
        }

        var cfStub = new StaticAdminCloudflareJwtValidator();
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

        Guid targetUserId;
        Guid targetVersionId;
        string docKey = $"handbook-{Guid.CreateVersion7():N}"[..24];

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
            await db.Database.EnsureCreatedAsync();

            var suffix = Guid.CreateVersion7().ToString("N")[..6].ToUpperInvariant();
            var admin = ApplicationUser.Create(UserBusinessId.Create($"USR-G{suffix}"), $"gov-{suffix}@eduquest.internal", "Gov Admin");
            var target = ApplicationUser.Create(UserBusinessId.Create($"USR-T{suffix}"), $"target-{suffix}@eduquest.internal", "Modified Name");
            var role = Role.Create($"GOVADMIN_{suffix}", "Governance Admin", "Full governance access");
            var wildcardPerm = await db.Permissions.FirstOrDefaultAsync(p => p.Code == "*")
                ?? Permission.Create("*", "Governance", "Wildcard test permission");
            var adminSession = admin.IssueSession("127.0.0.1", "TestHarness", TimeSpan.FromHours(1), DateTimeOffset.UtcNow);

            db.ApplicationUsers.AddRange(admin, target);
            db.Roles.Add(role);
            if (db.Entry(wildcardPerm).State == EntityState.Detached)
            {
                db.Permissions.Add(wildcardPerm);
            }

            await db.SaveChangesAsync();

            db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = wildcardPerm.Id });
            db.UserRoles.Add(new UserRole { ApplicationUserId = admin.Id, RoleId = role.Id, AssignedAtUtc = DateTimeOffset.UtcNow });

            // Seed a historical v1 snapshot with Original Name so SafeRestore can restore DisplayName selectively
            var v1 = RecordVersion.Create(
                entityType: nameof(ApplicationUser),
                entityId: target.Id.ToString(),
                versionNumber: 1,
                entityRowVersion: 1,
                snapshotJson: """{"DisplayName":"Original Canonical Name","RegistryDesiredStatus":"Enabled"}""",
                sourceAuditEventId: Guid.CreateVersion7(),
                capturedByActorId: admin.Id.ToString(),
                capturedAtUtc: DateTimeOffset.UtcNow.AddMinutes(-10));
            db.RecordVersions.Add(v1);
            await db.SaveChangesAsync();

            targetUserId = target.Id;
            targetVersionId = v1.Id;
            cfStub.Configure(admin.NormalizedEmail, adminSession.Id);
        }

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Cf-Access-Jwt-Assertion", "gov-admin-jwt");

        // 1. Hide parent + redundant child + sibling; intentionally include a fake Bearer JWT in AuditReason to prove redaction
        using (var hideReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/governance/section-visibility/hide")
        {
            Content = JsonContent.Create(new
            {
                documentKey = docKey,
                selections = new[]
                {
                    new { sectionPath = "billing", headingTitle = "Billing" },
                    new { sectionPath = "billing/payments", headingTitle = "Payments" }
                },
                auditReason = "Hide section during audit Bearer eyJhbGciOiJSUzI1NiJ9.eyJzdWIiOiI5OTkifQ.secret_sig_abc"
            })
        })
        {
            hideReq.Headers.Add("Idempotency-Key", $"hide-{Guid.CreateVersion7():N}");
            var hideResp = await client.SendAsync(hideReq);
            Assert.Equal(HttpStatusCode.OK, hideResp.StatusCode);

            var hideDto = await hideResp.Content.ReadFromJsonAsync<HideHeadingSectionsResultDto>();
            Assert.NotNull(hideDto);
            Assert.Equal(["billing"], hideDto.NormalizedRootHiddenPaths);
        }

        // Seed child explicitly hidden so we can test ParentHierarchyValidOnRestoreRule
        using (var childReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/governance/section-visibility/hide")
        {
            Content = JsonContent.Create(new
            {
                documentKey = docKey,
                selections = new[] { new { sectionPath = "billing/payments", headingTitle = "Payments" } },
                auditReason = "Track child heading explicitly hidden under parent."
            })
        })
        {
            childReq.Headers.Add("Idempotency-Key", $"hide-child-{Guid.CreateVersion7():N}");
            var resp = await client.SendAsync(childReq);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        }

        // 2. Attempt to restore child while parent 'billing' is still hidden -> 422 PARENT_SECTION_STILL_HIDDEN
        using (var orphanReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/governance/section-visibility/restore")
        {
            Content = JsonContent.Create(new
            {
                documentKey = docKey,
                sectionPath = "billing/payments",
                auditReason = "Attempt restoring child before parent."
            })
        })
        {
            orphanReq.Headers.Add("Idempotency-Key", $"orphan-{Guid.CreateVersion7():N}");
            var orphanResp = await client.SendAsync(orphanReq);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, orphanResp.StatusCode);

            using var errDoc = JsonDocument.Parse(await orphanResp.Content.ReadAsStringAsync());
            Assert.Equal("PARENT_SECTION_STILL_HIDDEN", errDoc.RootElement.GetProperty("errorCode").GetString());
        }

        // 3. Verify SearchAuditEvents returns redacted success audit AND out-of-band Failed audit for the rejected restore
        var auditPage = await client.GetFromJsonAsync<CursorPage<AuditEventSummaryDto>>(
            "/api/v1/governance/audit/events?limit=20");
        Assert.NotNull(auditPage);
        var hideAudit = auditPage.Items.First(e => e.CommandName == "Governance.HideHeadingSections" && (e.AuditReason ?? string.Empty).Contains("Hide section during audit", StringComparison.Ordinal));
        Assert.DoesNotContain("eyJhbGciOiJSUzI1NiJ9", hideAudit.AuditReason ?? "", StringComparison.Ordinal);
        Assert.Contains("[REDACTED]", hideAudit.AuditReason ?? "", StringComparison.Ordinal);
        Assert.Contains(auditPage.Items, e =>
            e.CommandName == "Governance.RestoreHeadingSection" &&
            e.ResultStatus == nameof(AuditResultStatus.Failed) &&
            e.ErrorCode == "PARENT_SECTION_STILL_HIDDEN");

        // 4. CompareRecordVersionDiff + SafeRestoreRecordFields selectively restores DisplayName on ApplicationUser
        var diff = await client.GetFromJsonAsync<RecordVersionDiffDto>(
            $"/api/v1/governance/safe-restore/versions/{targetVersionId}/diff?fields=DisplayName");
        Assert.NotNull(diff);
        Assert.False(diff.HasBlockingConflicts);
        Assert.Contains(diff.FieldDiffs, d => d.FieldName == "DisplayName" && d.Status == FieldRestoreDiffStatus.WillRestore);

        using (var restoreReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/governance/safe-restore/restore")
        {
            Content = JsonContent.Create(new
            {
                targetVersionId,
                expectedLiveRowVersion = diff.CurrentLiveRowVersion,
                fieldMask = new[] { "DisplayName" },
                auditReason = "Restore canonical display name after accidental bulk edit.",
                expectedLiveSnapshotJson = diff.CurrentLiveSnapshotJson
            })
        })
        {
            restoreReq.Headers.Add("Idempotency-Key", $"restore-{Guid.CreateVersion7():N}");
            var restoreResp = await client.SendAsync(restoreReq);
            Assert.Equal(HttpStatusCode.OK, restoreResp.StatusCode);

            var restoreDto = await restoreResp.Content.ReadFromJsonAsync<SafeRestoreResultDto>();
            Assert.NotNull(restoreDto);
            Assert.Contains("DisplayName", restoreDto.RestoredFields);
        }

        // Verify live user DisplayName was restored and RowVersion incremented
        using (var verifyScope = factory.Services.CreateScope())
        {
            var db = verifyScope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
            var reloaded = await db.ApplicationUsers.AsNoTracking().SingleAsync(u => u.Id == targetUserId);
            Assert.Equal("Original Canonical Name", reloaded.DisplayName);
            Assert.True(reloaded.RowVersion > diff.CurrentLiveRowVersion);
        }
    }

    private sealed class StaticAdminCloudflareJwtValidator : ICloudflareAccessJwtValidator
    {
        private string _subject = string.Empty;
        private Guid _sessionId;

        public void Configure(string subject, Guid sessionId)
        {
            _subject = subject;
            _sessionId = sessionId;
        }

        public Task<CloudflareJwtValidationResult> ValidateAsync(string token, CancellationToken ct) =>
            Task.FromResult(new CloudflareJwtValidationResult(true, _subject, _subject, _sessionId, [], []));
    }
}
