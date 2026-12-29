using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Domain.Core.Employees;
using EduQuest.Domain.Identity.AccessControl;
using EduQuest.Domain.Identity.Users;
using EduQuest.Domain.Migration.Rehearsals;
using EduQuest.Domain.Notifications.Deliveries;
using EduQuest.Domain.Notifications.Rules;
using EduQuest.Infrastructure.GoogleSheets.Contracts;
using EduQuest.Infrastructure.GoogleSheets.Synchronization;
using EduQuest.Infrastructure.Persistence.Context;
using EduQuest.Infrastructure.Persistence.Outbox;
using EduQuest.Infrastructure.Persistence.Repositories.Migration;
using EduQuest.Integration.Tests.Fixtures;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace EduQuest.Integration.Tests.Regression;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class V180RegressionTests(PostgresTestFixture fixture)
{
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task M1_M3c_SyncHealthThresholds_DuplicateEmailDedup_AndFullReconcileDeletion_ShouldWork()
    {
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
            b.ConfigureStagingTestHost(fixture.ConnectionString));

        var suffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        await using (var clearCmd = fixture.DataSource.CreateCommand("DELETE FROM migration.login_registry_shadow_rows;"))
            await clearCmd.ExecuteNonQueryAsync();

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
        var sync = scope.ServiceProvider.GetRequiredService<ILoginRegistrySyncService>();

        // Empty shadow table => AwaitingFirstSync (never hardcoded Healthy)
        var initialHealth = await sync.GetHealthAsync(CancellationToken.None);
        Assert.Equal("AwaitingFirstSync", initialHealth.Status);

        var userA = ApplicationUser.Create(UserBusinessId.Create($"USR-A{suffix}"), $"synca-{suffix}@eduquest.internal", "Sync A");
        var userB = ApplicationUser.Create(UserBusinessId.Create($"USR-B{suffix}"), $"syncb-{suffix}@eduquest.internal", "Sync B");
        userA.IssueSession("127.0.0.1", "Test", TimeSpan.FromHours(1), DateTimeOffset.UtcNow);
        db.ApplicationUsers.AddRange(userA, userB);
        await db.SaveChangesAsync();

        // Duplicate email in input must deduplicate cleanly; freshly synced => Healthy
        var first = await sync.SynchronizeAsync("FullReconcile", null, [
            new LoginRegistrySheetEntry(userA.BusinessId.Value, userA.NormalizedEmail, true),
            new LoginRegistrySheetEntry(userA.BusinessId.Value, userA.NormalizedEmail, true),
            new LoginRegistrySheetEntry(userB.BusinessId.Value, userB.NormalizedEmail, true)
        ], CancellationToken.None);
        Assert.Equal(2, first.ObservedRows);
        Assert.Equal("Healthy", (await sync.GetHealthAsync(CancellationToken.None)).Status);

        // Removing userA on FullReconcile disables userA and revokes active session
        var second = await sync.SynchronizeAsync("FullReconcile", null, [
            new LoginRegistrySheetEntry(userB.BusinessId.Value, userB.NormalizedEmail, true)
        ], CancellationToken.None);
        Assert.True(second.RevokedSessions >= 1);

        var reloadedA = await db.ApplicationUsers.AsNoTracking().SingleAsync(u => u.Id == userA.Id);
        Assert.Equal(RegistryDesiredStatus.Disabled, reloadedA.RegistryDesiredStatus);

        // Backdating observation > 1h => Stale
        await using (var staleCmd = fixture.DataSource.CreateCommand(
            "UPDATE migration.login_registry_shadow_rows SET last_observed_at_utc = NOW() - INTERVAL '2 hours';"))
            await staleCmd.ExecuteNonQueryAsync();
        Assert.Equal("Stale", (await sync.GetHealthAsync(CancellationToken.None)).Status);
    }

    [Fact]
    public async Task M2_M3a_M3b_B7b_NotificationRules_LiveContractDrift_FailClosedExport_AndWideProvenance_ShouldWork()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var cfStub = new StaticV180JwtStub();
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.ConfigureStagingTestHost(fixture.ConnectionString);
            b.ConfigureServices(s =>
            {
                s.RemoveAll<ICloudflareAccessJwtValidator>();
                s.AddSingleton<ICloudflareAccessJwtValidator>(cfStub);
            });
        });

        using (var seedScope = factory.Services.CreateScope())
        {
            var db = seedScope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
            var wildcard = await db.Permissions.FirstOrDefaultAsync(p => p.Code == "*")
                ?? Permission.Create("*", "System", "Wildcard");
            if (db.Entry(wildcard).State == EntityState.Detached) db.Permissions.Add(wildcard);

            var admin = ApplicationUser.Create(UserBusinessId.Create($"USR-R{suffix}"), $"v180-{suffix}@eduquest.internal", "V180 Admin");
            var role = Role.Create($"V180_{suffix}", "V180 Admin", "Test role");
            var sess = admin.IssueSession("127.0.0.1", "Test", TimeSpan.FromHours(1), DateTimeOffset.UtcNow);
            db.ApplicationUsers.Add(admin);
            db.Roles.Add(role);
            await db.SaveChangesAsync();
            db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = wildcard.Id });
            db.UserRoles.Add(new UserRole { ApplicationUserId = admin.Id, RoleId = role.Id, AssignedAtUtc = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();
            cfStub.Register("v180-jwt", admin.NormalizedEmail, sess.Id);
        }

        // M2: Upsert a custom NotificationRule for EmployeeOffboarding and verify OutboxNotificationDispatcher honors it
        var ruleCode = $"RULE_OFF_{suffix}";
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Cf-Access-Jwt-Assertion", "v180-jwt");

        using (var req = new HttpRequestMessage(HttpMethod.Put, "/api/v1/notifications/rules")
        {
            Content = JsonContent.Create(new
            {
                code = ruleCode, name = "Custom Offboarding Rule", triggerType = NotificationTriggerType.EmployeeOffboarding,
                leadDays = (int?)null, severity = NotificationSeverity.Critical, targetRoleOrScope = $"SecOps_{suffix}",
                isEnabled = true, description = "Test custom routing", expectedRowVersion = (long?)null
            })
        })
        {
            req.Headers.Add("Idempotency-Key", $"v180-rule-{suffix}");
            Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(req)).StatusCode);
        }

        try
        {
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
            var evt = new EmployeeStatusChangedDomainEvent(Guid.CreateVersion7(), $"EMP-{suffix}", "Active", "Terminated", true, "Offboard", DateTimeOffset.UtcNow);
            var handler = new OffboardingNotificationOutboxHandler(db);
            await handler.HandleAsync(JsonSerializer.Serialize(evt, WebJson), $"corr-{suffix}", CancellationToken.None);

            var routed = await db.Notifications.AsNoTracking().FirstOrDefaultAsync(n => n.RuleCode == ruleCode);
            Assert.NotNull(routed);
            Assert.Equal(NotificationSeverity.Critical, routed!.Severity);
            Assert.Equal($"SecOps_{suffix}", routed.RecipientScope);

            // M3a: Live SchemaContractDetector detects drifted live headers
            var detector = new SchemaContractDetector(new MigrationRepository(db), new DriftedSheetGatewayStub(), new SchemaContractCatalog());
            var gate = await detector.EvaluateAsync("EmployeesV1", "live-sheet-01", CancellationToken.None);
            Assert.Equal(SchemaContractGateStatus.DriftDetected, gate.Status);

            // M3b: BatchedReportingSheetExporter fails closed when dryRun=false and credentials are unconfigured
            var exporter = scope.ServiceProvider.GetRequiredService<IReportingSheetExporter>();
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                exporter.ExportSummaryAsync("SubscriptionDueSummary", "sheet-1234567890", dryRun: false, CancellationToken.None));

            // B7b: Wide target_business_id (200 chars) persists cleanly without varchar(64) overflow
            var run = MigrationRun.RecordCompletedRehearsal($"wb-{suffix}", $"sha256-{suffix}", true, 1, 1, 0, 0, 0, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);
            var wideBizId = $"SVC-LONG:{new string('a', 190)}";
            db.MigrationRuns.Add(run);
            db.SourceRecordProvenances.Add(SourceRecordProvenance.Create(run.Id, "ThirdPartyServices", 2, "hash-1", "ServiceAccount", wideBizId, DateTimeOffset.UtcNow));
            await db.SaveChangesAsync();
            Assert.Equal(wideBizId, (await db.SourceRecordProvenances.AsNoTracking().SingleAsync(p => p.MigrationRunId == run.Id)).TargetBusinessId);
        }
        finally
        {
            await using var cleanup = fixture.DataSource.CreateCommand("DELETE FROM notifications.notification_rules WHERE code = @code;");
            cleanup.Parameters.AddWithValue("code", ruleCode);
            await cleanup.ExecuteNonQueryAsync();
        }
    }

    private sealed class DriftedSheetGatewayStub : IReadOnlySheetGateway
    {
        public Task<IReadOnlyList<RawSheetTabPayload>> ReadWorkbookTabsAsync(string spreadsheetId, IReadOnlyCollection<string>? tabFilter, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<RawSheetTabPayload>>([new RawSheetTabPayload("Employees", ["UnexpectedHeader1", "UnexpectedHeader2"], [])]);
    }

    private sealed class StaticV180JwtStub : ICloudflareAccessJwtValidator
    {
        private readonly Dictionary<string, (string Email, Guid Sid)> _map = new(StringComparer.Ordinal);
        public void Register(string token, string email, Guid sid) => _map[token] = (email, sid);
        public Task<CloudflareJwtValidationResult> ValidateAsync(string token, CancellationToken ct) =>
            Task.FromResult(_map.TryGetValue(token, out var v)
                ? new CloudflareJwtValidationResult(true, v.Email, v.Email, v.Sid, [], [])
                : CloudflareJwtValidationResult.Invalid("CF_JWT_INVALID", "Unknown token."));
    }
}
