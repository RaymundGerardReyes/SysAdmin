using System.Reflection;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Features.Integrations.ZohoBigin;
using EduQuest.Application.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.GoogleChat;
using EduQuest.Domain.Integrations.ZohoBigin;
using EduQuest.Domain.Reporting.CrmDistribution;
using EduQuest.Infrastructure;
using EduQuest.Infrastructure.BackgroundWorkers;
using EduQuest.Infrastructure.Persistence.Context;
using EduQuest.Infrastructure.Persistence.Governance;
using EduQuest.Infrastructure.Persistence.Outbox;
using EduQuest.Infrastructure.ZohoBigin;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Xunit;

namespace EduQuest.Integration.Tests.Regression;

public sealed class ZohoBiginGovernanceSecurityRegressionTests
{
    private static ServiceProvider BuildValidatedProvider()
    {
        var cfg = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:EduQuestDb"] = "Host=localhost;Port=5432;Database=reg_test;Username=postgres;Password=reg",
            ["Integrations:ZohoBigin:Enabled"] = "false"
        }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IHostEnvironment>(new HostingEnvironment { EnvironmentName = Environments.Development });
        services.AddEduQuestInfrastructure(cfg);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    [Fact]
    public void RT026_029_ChangeSetAuditCollector_ExcludesAllFourZohoBiginTables()
    {
        var opts = new DbContextOptionsBuilder<EduQuestDbContext>().UseNpgsql("Host=localhost;Database=dummy").Options;
        using var db = new EduQuestDbContext(opts);
        var now = DateTimeOffset.UtcNow;
        var blob = ProtectedTokenBlob.Create([1, 2], new byte[12], new byte[16], 1);

        db.ZohoBiginConnections.Add(ZohoBiginConnection.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), ZohoBiginDataCenter.Us, "s", blob, now.AddHours(1), blob, now));
        db.ZohoBiginParentCacheRecords.Add(ZohoBiginParentCacheRecord.Create("Pipelines", "P1", "D", null, null, null, null, null, null, null, null, now, now));
        db.ZohoBiginActivitySnapshots.Add(ZohoBiginActivitySnapshot.Create("Tasks", "T1", "S", null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, now));
        db.ZohoBiginAuditEvents.Add(ZohoBiginAuditEvent.Create("T1", "Ana", "Added", "Tasks", "S", "", "", "", now, "2026-12-31 00:00:00", "", "LiveActive", now));

        var collector = new ChangeSetAuditCollector();
        typeof(ChangeSetAuditCollector)
            .GetMethod("CapturePendingChanges", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(collector, [db]);
        var drained = (System.Collections.ICollection)typeof(ChangeSetAuditCollector)
            .GetMethod("Drain", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(collector, null)!;
        Assert.Empty(drained);
    }

    [Fact]
    public void RT030_031_SafeRestoreAppliers_AndWorkerDiScopeValidation_RemainIntact()
    {
        using var sp = BuildValidatedProvider();
        using var scope = sp.CreateScope();
        var appliers = scope.ServiceProvider.GetServices<ISafeRestoreTargetApplier>().ToArray();
        Assert.Equal(7, appliers.Length);
        Assert.DoesNotContain(appliers, a => a.GetType().Name.Contains("ZohoBigin", StringComparison.OrdinalIgnoreCase));

        var workerCtor = typeof(ZohoBiginSyncWorker).GetConstructors().Single();
        Assert.DoesNotContain(workerCtor.GetParameters(), p => p.ParameterType == typeof(EduQuestDbContext));
        Assert.Contains(workerCtor.GetParameters(), p => p.ParameterType == typeof(IServiceScopeFactory));
    }

    [Fact]
    public async Task RT032_GetZohoBiginStatusQueryHandler_ShortCircuitsWithoutCallingRepositoryWhenDisabled()
    {
        var repoCalled = false;
        var handler = new GetZohoBiginStatusQueryHandler(new DisabledOAuthStub(), new ThrowingRepoStub(() => repoCalled = true));
        var res = await handler.HandleAsync(new GetZohoBiginStatusQuery(), CancellationToken.None);
        Assert.True(res.IsSuccess);
        Assert.False(res.Value.IsEnabled);
        Assert.False(repoCalled);
    }

    [Fact]
    public void RT033_034_BiginApiClientIsStrictlyGet_AndDefaultScopesContainZeroAllOrWrite()
    {
        var methods = typeof(ZohoBiginApiClient).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        Assert.All(methods, m => Assert.True(
            m.Name.StartsWith("Get", StringComparison.Ordinal) || m.Name.StartsWith("Fetch", StringComparison.Ordinal)));
        Assert.All(ZohoBiginOptions.DefaultRequiredReadScopes, s =>
        {
            Assert.EndsWith(".READ", s, StringComparison.Ordinal);
            Assert.DoesNotContain(".ALL", s, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(".WRITE", s, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public void RT035_037_PermissionCatalog_SourceKindEnumValues_AndOutboxHandlerCount_Hold()
    {
        Assert.Contains("Integrations.GetZohoBiginStatus", PermissionCatalog.KnownCodes);
        Assert.Contains("Integrations.ManageZohoBigin", PermissionCatalog.KnownCodes);
        Assert.Contains("Integrations.SyncZohoBiginNow", PermissionCatalog.KnownCodes);
        Assert.Equal(PermissionCatalog.All.Count, PermissionCatalog.KnownCodes.Count);

        Assert.Equal(1, (int)CrmScheduleSourceKind.StagedFile);
        Assert.Equal(2, (int)CrmScheduleSourceKind.GoogleSheet);
        Assert.Equal(3, (int)CrmScheduleSourceKind.ZohoBiginLiveApi);

        using var sp = BuildValidatedProvider();
        using var scope = sp.CreateScope();
        Assert.Equal(17, scope.ServiceProvider.GetServices<IOutboxEventHandler>().Count());
    }

    [Fact]
    public void RT038_040_OpenApiDtoSafety_AndBigin50FieldCap_Hold()
    {
        var dtoTypes = typeof(ZohoBiginStatusDto).Assembly.GetTypes()
            .Where(t => t.Namespace == typeof(ZohoBiginStatusDto).Namespace && t.Name.StartsWith("ZohoBigin", StringComparison.Ordinal));
        foreach (var t in dtoTypes)
        {
            foreach (var ctor in t.GetConstructors())
            {
                foreach (var p in ctor.GetParameters())
                {
                    Assert.False(p.ParameterType == typeof(DateTimeOffset) && p.HasDefaultValue,
                        $"{t.Name}.{p.Name} must not be DateTimeOffset = default (breaks .NET 10 OpenAPI).");
                }
            }
        }

        foreach (var mod in new[] { "Tasks", "Events", "Calls", "Notes" })
        {
            var count = ZohoBiginSyncHelpers.BuildFieldParam(mod, null).Split(',').Length;
            Assert.InRange(count, 1, 50);
        }
    }

    [Fact]
    public void RT041_042_OpenApiSpecContainsAllSixZohoBiginPathsAndUseZohoBiginLiveFlag()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "..", ".."));
        var openApiPath = Path.Combine(root, "apps", "api", "openapi", "eduquest-api.v1.json");
        var json = File.ReadAllText(openApiPath);
        Assert.Contains("/api/v1/integrations/zoho-bigin/status", json);
        Assert.Contains("/api/v1/integrations/zoho-bigin/oauth-authorize-url", json);
        Assert.Contains("/api/v1/integrations/zoho-bigin/connect", json);
        Assert.Contains("/api/v1/integrations/zoho-bigin/connection", json);
        Assert.Contains("/api/v1/integrations/zoho-bigin/preflight", json);
        Assert.Contains("/api/v1/integrations/zoho-bigin/sync", json);
        Assert.Contains("useZohoBiginLive", json);
    }

    private sealed class DisabledOAuthStub : IZohoBiginOAuthService
    {
        public bool IsEnabled => false;
        public bool IsRedirectConfigured => false;
        public IReadOnlyList<string> RequiredReadScopes => [];
        public Result<ZohoBiginAuthorizeUrlDto> BuildAuthorizeUrl(ZohoBiginDataCenter dc, string? r) => throw new NotImplementedException();
        public Task<Result<ZohoBiginTokenExchangeResult>> ExchangeAuthorizationCodeAsync(ZohoBiginDataCenter dc, string c, string? r, bool s, CancellationToken ct) => throw new NotImplementedException();
        public Task<Result<ZohoBiginTokenExchangeResult>> RefreshAccessTokenAsync(ZohoBiginDataCenter dc, string rt, CancellationToken ct) => throw new NotImplementedException();
        public Task RevokeTokenBestEffortAsync(ZohoBiginDataCenter dc, string t, CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class ThrowingRepoStub(Action onCall) : IZohoBiginConnectionRepository
    {
        public Task<ZohoBiginConnection?> GetSingletonAsync(CancellationToken ct) { onCall(); throw new InvalidOperationException(); }
        public Task AddAsync(ZohoBiginConnection connection, CancellationToken ct) { onCall(); throw new InvalidOperationException(); }
        public Task<ZohoBiginCacheCountsDto> GetCacheCountsAsync(CancellationToken ct) { onCall(); throw new InvalidOperationException(); }
    }
}
