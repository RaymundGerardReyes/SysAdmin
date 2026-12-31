using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Domain.Integrations.ZohoBigin;
using EduQuest.Infrastructure.Persistence.Context;
using EduQuest.Infrastructure.ZohoBigin;
using EduQuest.Integration.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EduQuest.Integration.Tests.Integrations;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class ZohoBiginDbAndSyncIntegrationTests(PostgresTestFixture fixture)
{
    private static async Task<ZohoBiginConnection> SeedConnectedAsync(ZohoBiginTestHost host, DateTimeOffset expiresAtUtc)
    {
        using var scope = host.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
        var protector = scope.ServiceProvider.GetRequiredService<IZohoBiginTokenProtector>();
        var id = Guid.CreateVersion7();
        var acc = await protector.ProtectAsync(id, "access", "initial-access", CancellationToken.None);
        var refTok = await protector.ProtectAsync(id, "refresh", "initial-refresh", CancellationToken.None);
        var conn = ZohoBiginConnection.Create(id, Guid.CreateVersion7(), ZohoBiginDataCenter.Us, "ZohoBigin.modules.tasks.READ", acc, expiresAtUtc, refTok, DateTimeOffset.UtcNow);
        db.ZohoBiginConnections.Add(conn);
        await db.SaveChangesAsync();
        return conn;
    }

    [Fact]
    public async Task IT001_SingletonConnectionKey_EnforcesUniqueConstraint()
    {
        await using var host = new ZohoBiginTestHost(fixture);
        await host.ResetBiginTablesAsync();
        await SeedConnectedAsync(host, DateTimeOffset.UtcNow.AddHours(1));
        await Assert.ThrowsAsync<DbUpdateException>(() => SeedConnectedAsync(host, DateTimeOffset.UtcNow.AddHours(1)));
    }

    [Fact]
    public async Task IT002_TokenManager_DecryptsValidTokenWithoutHittingOAuth()
    {
        await using var host = new ZohoBiginTestHost(fixture);
        await host.ResetBiginTablesAsync();
        await SeedConnectedAsync(host, DateTimeOffset.UtcNow.AddHours(1));

        using var scope = host.Factory.Services.CreateScope();
        var tm = scope.ServiceProvider.GetRequiredService<ZohoBiginTokenManager>();
        var res = await tm.GetValidAccessTokenAsync(false, CancellationToken.None);
        Assert.True(res.IsSuccess);
        Assert.Equal("initial-access", res.Value.AccessToken);
        Assert.Empty(host.StubHandler.Requests);
    }

    [Fact]
    public async Task IT003_TokenManager_ProactivelyRefreshesExpiringTokenAndPersistsCiphertext()
    {
        await using var host = new ZohoBiginTestHost(fixture);
        await host.ResetBiginTablesAsync();
        await SeedConnectedAsync(host, DateTimeOffset.UtcNow.AddMinutes(2));

        using var scope = host.Factory.Services.CreateScope();
        var tm = scope.ServiceProvider.GetRequiredService<ZohoBiginTokenManager>();
        var res = await tm.GetValidAccessTokenAsync(false, CancellationToken.None);
        Assert.True(res.IsSuccess);
        Assert.Equal("zbigin-access-live", res.Value.AccessToken);
        Assert.Contains(host.StubHandler.Requests, r => r.RequestUri!.ToString().Contains("/oauth/v2/token"));
    }

    [Fact]
    public async Task IT004_TokenManager_MarksNeedsReauthorizationOnOAuthError()
    {
        await using var host = new ZohoBiginTestHost(fixture);
        await host.ResetBiginTablesAsync();
        host.StubHandler.OAuthRefreshError = true;
        await SeedConnectedAsync(host, DateTimeOffset.UtcNow.AddMinutes(1));

        using var scope = host.Factory.Services.CreateScope();
        var tm = scope.ServiceProvider.GetRequiredService<ZohoBiginTokenManager>();
        var res = await tm.GetValidAccessTokenAsync(false, CancellationToken.None);
        Assert.True(res.IsFailure);
        var db = scope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
        var conn = await db.ZohoBiginConnections.SingleAsync();
        Assert.Equal(ZohoBiginConnectionStatus.NeedsReauthorization, conn.Status);
    }

    [Fact]
    public async Task IT005_009_SyncOrchestrator_FullBackfill_IdempotentReSync_LiveDiff_DeletedHydration_AndCounts()
    {
        await using var host = new ZohoBiginTestHost(fixture);
        await host.ResetBiginTablesAsync();
        await SeedConnectedAsync(host, DateTimeOffset.UtcNow.AddHours(1));

        using (var scope = host.Factory.Services.CreateScope())
        {
            var orch = scope.ServiceProvider.GetRequiredService<IZohoBiginSyncOrchestrator>();
            // IT-005 & IT-009: Full backfill + /actions/count drift summary
            var r1 = await orch.SyncAsync(true, CancellationToken.None);
            Assert.True(r1.IsSuccess);
            Assert.Equal(1, r1.Value.PipelinesSynced);
            Assert.Equal(1, r1.Value.ContactsSynced);
            Assert.Equal(1, r1.Value.AccountsSynced);
            Assert.Equal(4, r1.Value.ActiveActivitiesUpserted);
            Assert.True(r1.Value.AuditEventsAppended >= 4);
            Assert.Contains("Tasks: 1/1", r1.Value.CountDriftSummary);

            // IT-006: Idempotent re-sync appends 0 duplicate audit rows
            var r2 = await orch.SyncAsync(false, CancellationToken.None);
            Assert.True(r2.IsSuccess);
            Assert.Equal(0, r2.Value.AuditEventsAppended);

            // IT-007: Newer Modified_Time appends 1 LiveDiff Updated event
            host.StubHandler.TaskModifiedTime = DateTimeOffset.UtcNow.AddMinutes(1).ToString("yyyy-MM-ddTHH:mm:sszzz");
            var r3 = await orch.SyncAsync(false, CancellationToken.None);
            Assert.True(r3.IsSuccess);
            Assert.Equal(1, r3.Value.AuditEventsAppended);

            // IT-008: Permanent /Tasks/deleted hydrates AccountName & Pipeline from Postgres snapshot
            host.StubHandler.DeletedTasksJson = """{"data":[{"id":"T-1","type":"permanent","deleted_by":null,"display_name":null,"deleted_time":"2026-12-31T08:00:00+08:00"}],"info":{"more_records":false}}""";
            var r4 = await orch.SyncAsync(true, CancellationToken.None);
            Assert.True(r4.IsSuccess);
            Assert.Equal(1, r4.Value.DeletedRecordsProcessed);
        }

        using (var verify = host.Factory.Services.CreateScope())
        {
            var db = verify.ServiceProvider.GetRequiredService<EduQuestDbContext>();
            var delEvt = await db.ZohoBiginAuditEvents.AsNoTracking().SingleAsync(e => e.Action == "Deleted" && e.BiginRecordId == "T-1");
            Assert.Equal("Metro High", delEvt.AccountName);
            Assert.Equal("Schools / Renewal", delEvt.Pipeline);
            Assert.Equal("DeletedWithSnapshot", delEvt.ResolutionSource);

            // IT-017: Cache counts exclude deleted Task
            var repo = verify.ServiceProvider.GetRequiredService<IZohoBiginConnectionRepository>();
            var counts = await repo.GetCacheCountsAsync(CancellationToken.None);
            Assert.Equal(0, counts.TasksCount);
            Assert.Equal(1, counts.EventsCount);
            Assert.Equal(1, counts.CallsCount);
        }
    }

    [Fact]
    public async Task IT010_SyncOrchestrator_SkipsOptionalNotesOn403WithoutFailingCoreModules()
    {
        await using var host = new ZohoBiginTestHost(fixture);
        await host.ResetBiginTablesAsync();
        host.StubHandler.NotesForbidden = true;
        await SeedConnectedAsync(host, DateTimeOffset.UtcNow.AddHours(1));

        using var scope = host.Factory.Services.CreateScope();
        var res = await scope.ServiceProvider.GetRequiredService<IZohoBiginSyncOrchestrator>().SyncAsync(true, CancellationToken.None);
        Assert.True(res.IsSuccess);
        Assert.Equal(3, res.Value.ActiveActivitiesUpserted);
    }

    [Fact]
    public async Task IT011_012_SyncOrchestrator_Handles500AsSyncError_And401ScopeMismatchAsNeedsReauth()
    {
        await using var host = new ZohoBiginTestHost(fixture);
        await host.ResetBiginTablesAsync();
        await SeedConnectedAsync(host, DateTimeOffset.UtcNow.AddHours(1));

        host.StubHandler.TasksServerError = true;
        using (var s1 = host.Factory.Services.CreateScope())
        {
            var r1 = await s1.ServiceProvider.GetRequiredService<IZohoBiginSyncOrchestrator>().SyncAsync(true, CancellationToken.None);
            Assert.True(r1.IsFailure);
            var conn = await s1.ServiceProvider.GetRequiredService<EduQuestDbContext>().ZohoBiginConnections.SingleAsync();
            Assert.Equal(ZohoBiginConnectionStatus.SyncError, conn.Status);
        }

        host.StubHandler.TasksServerError = false;
        host.StubHandler.ScopeMismatchOnTasks = true;
        using (var s2 = host.Factory.Services.CreateScope())
        {
            var r2 = await s2.ServiceProvider.GetRequiredService<IZohoBiginSyncOrchestrator>().SyncAsync(true, CancellationToken.None);
            Assert.True(r2.IsFailure);
            var conn = await s2.ServiceProvider.GetRequiredService<EduQuestDbContext>().ZohoBiginConnections.SingleAsync();
            Assert.Equal(ZohoBiginConnectionStatus.NeedsReauthorization, conn.Status);
        }
    }

    [Fact]
    public async Task IT013_EnsureFreshForScheduledReport_SkipsHttpWhenCacheIsRecent()
    {
        await using var host = new ZohoBiginTestHost(fixture);
        await host.ResetBiginTablesAsync();
        await SeedConnectedAsync(host, DateTimeOffset.UtcNow.AddHours(1));

        using var scope = host.Factory.Services.CreateScope();
        var orch = scope.ServiceProvider.GetRequiredService<IZohoBiginSyncOrchestrator>();
        await orch.EnsureFreshForScheduledReportAsync(TimeSpan.FromMinutes(15), CancellationToken.None);
        var countAfterFirst = host.StubHandler.Requests.Count;
        Assert.True(countAfterFirst > 0);
        await orch.EnsureFreshForScheduledReportAsync(TimeSpan.FromMinutes(15), CancellationToken.None);
        Assert.Equal(countAfterFirst, host.StubHandler.Requests.Count);
    }

    [Fact]
    public async Task IT014_016_PreflightVerifier_VerifiesAdmin_NonAdminWarning_AndLegacyCallsSchema()
    {
        await using var host = new ZohoBiginTestHost(fixture);
        await host.ResetBiginTablesAsync();
        await SeedConnectedAsync(host, DateTimeOffset.UtcNow.AddHours(1));

        using var scope = host.Factory.Services.CreateScope();
        var pf = scope.ServiceProvider.GetRequiredService<IZohoBiginPreflightVerifier>();

        var rAdmin = await pf.VerifyActiveConnectionAsync(CancellationToken.None);
        Assert.True(rAdmin.IsSuccess);
        Assert.True(rAdmin.Value.IsAdminProfile);
        Assert.True(rAdmin.Value.SupportsIfModifiedSince);
        Assert.Equal(5, rAdmin.Value.Checks.Count);

        host.StubHandler.AdminProfile = false;
        host.StubHandler.LegacyCallsSchema = true;
        var rStd = await pf.VerifyActiveConnectionAsync(CancellationToken.None);
        Assert.True(rStd.IsSuccess);
        Assert.False(rStd.Value.IsAdminProfile);
        Assert.True(rStd.Value.CallsUsesLegacyWhoWhatKeys);
    }

    [Fact]
    public async Task IT018_SyncOrchestrator_ReturnsNotFoundWhenDisconnected()
    {
        await using var host = new ZohoBiginTestHost(fixture);
        await host.ResetBiginTablesAsync();
        using var scope = host.Factory.Services.CreateScope();
        var res = await scope.ServiceProvider.GetRequiredService<IZohoBiginSyncOrchestrator>().SyncAsync(false, CancellationToken.None);
        Assert.True(res.IsFailure);
        Assert.Equal("ZBIGIN_NOT_CONNECTED", res.Error.Code);
    }
}
