using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Domain.Integrations.ZohoBigin;
using EduQuest.Infrastructure.Persistence.Context;
using EduQuest.Integration.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EduQuest.Integration.Tests.Integrations;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class ZohoBiginApiEndpointsIntegrationTests(PostgresTestFixture fixture)
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task IT019_020_StatusEndpoint_Enforces401UnauthenticatedAnd403Forbidden()
    {
        await using var host = new ZohoBiginTestHost(fixture);
        using var anon = host.Factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anon.GetAsync("/api/v1/integrations/zoho-bigin/status")).StatusCode);

        var (noPermClient, _) = await host.CreateAuthedClientAsync(["Reporting.GetWorkspaceOverview"]);
        using (noPermClient)
            Assert.Equal(HttpStatusCode.Forbidden, (await noPermClient.GetAsync("/api/v1/integrations/zoho-bigin/status")).StatusCode);
    }

    [Fact]
    public async Task IT021_StatusEndpoint_ShortCircuitsCleanlyWhenFeatureDisabled()
    {
        await using var host = new ZohoBiginTestHost(fixture, enabled: false);
        var (client, _) = await host.CreateAuthedClientAsync(["Integrations.GetZohoBiginStatus"]);
        using (client)
        {
            var resp = await client.GetAsync("/api/v1/integrations/zoho-bigin/status");
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            var dto = await resp.Content.ReadFromJsonAsync<ZohoBiginStatusDto>(JsonOpts);
            Assert.False(dto!.IsEnabled);
            Assert.Equal("Disabled", dto.Status);
        }
    }

    [Fact]
    public async Task IT023_024_AuthorizeUrl_ReturnsRegionalConsentUrlForAdminAnd403ForNonManager()
    {
        await using var host = new ZohoBiginTestHost(fixture);
        var (viewer, _) = await host.CreateAuthedClientAsync(["Integrations.GetZohoBiginStatus"]);
        using (viewer)
            Assert.Equal(HttpStatusCode.Forbidden, (await viewer.GetAsync("/api/v1/integrations/zoho-bigin/oauth-authorize-url?dataCenter=Eu")).StatusCode);

        var (admin, _) = await host.CreateAuthedClientAsync(["Integrations.ManageZohoBigin"]);
        using (admin)
        {
            var resp = await admin.GetAsync("/api/v1/integrations/zoho-bigin/oauth-authorize-url?dataCenter=Eu");
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            var dto = await resp.Content.ReadFromJsonAsync<ZohoBiginAuthorizeUrlDto>(JsonOpts);
            Assert.StartsWith("https://accounts.zoho.eu/oauth/v2/auth?", dto!.AuthorizeUrl);
        }
    }

    [Fact]
    public async Task IT025_026_ConnectEndpoint_ValidatesCsrfHeaderAndDataCenter()
    {
        await using var host = new ZohoBiginTestHost(fixture);
        var (admin, _) = await host.CreateAuthedClientAsync(["Integrations.ManageZohoBigin"]);
        using (admin)
        {
            var noCsrf = await admin.PostAsJsonAsync("/api/v1/integrations/zoho-bigin/connect", new { dataCenter = "Us", authorizationCode = "code-1", isSelfClient = true });
            Assert.Equal(HttpStatusCode.BadRequest, noCsrf.StatusCode);

            using var badDcReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/integrations/zoho-bigin/connect")
            {
                Content = JsonContent.Create(new { dataCenter = "InvalidDC", authorizationCode = "code-1", isSelfClient = true })
            };
            badDcReq.Headers.Add("X-Requested-With", "XmlHttpRequest");
            var badDc = await admin.SendAsync(badDcReq);
            Assert.Equal(HttpStatusCode.BadRequest, badDc.StatusCode);
        }
    }

    [Fact]
    public async Task IT022_027_034_FullEndpointLifecycle_ConnectSelfClient_RedirectReconnect_Preflight_Sync_Status_Disconnect()
    {
        await using var host = new ZohoBiginTestHost(fixture);
        await host.ResetBiginTablesAsync();
        var (admin, _) = await host.CreateAuthedClientAsync(["*"]);
        var (viewerOnly, _) = await host.CreateAuthedClientAsync(["Integrations.GetZohoBiginStatus"]);

        using (admin)
        using (viewerOnly)
        {
            // IT-022: Not connected initially
            var s0 = await (await viewerOnly.GetAsync("/api/v1/integrations/zoho-bigin/status")).Content.ReadFromJsonAsync<ZohoBiginStatusDto>(JsonOpts);
            Assert.False(s0!.IsConnected);

            // IT-027: Connect via Self-Client
            using var connReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/integrations/zoho-bigin/connect")
            {
                Content = JsonContent.Create(new { dataCenter = "Us", authorizationCode = "1000.selfclient", isSelfClient = true })
            };
            connReq.Headers.Add("X-Requested-With", "XmlHttpRequest");
            var connResp = await admin.SendAsync(connReq);
            Assert.Equal(HttpStatusCode.OK, connResp.StatusCode);
            var connDto = await connResp.Content.ReadFromJsonAsync<ZohoBiginStatusDto>(JsonOpts);
            Assert.True(connDto!.IsConnected);
            Assert.True(connDto.IsAdminProfile);
            Assert.Equal("EduQuest Bigin", connDto.OrgName);

            // IT-028 & IT-029: Reconnect via OAuth Redirect updates existing singleton cleanly
            using var reconnReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/integrations/zoho-bigin/connect")
            {
                Content = JsonContent.Create(new { dataCenter = "Us", authorizationCode = "1000.oauthredirect", redirectUri = "http://localhost:3000/reporting/crm-intelligence", isSelfClient = false })
            };
            reconnReq.Headers.Add("X-Requested-With", "XmlHttpRequest");
            Assert.Equal(HttpStatusCode.OK, (await admin.SendAsync(reconnReq)).StatusCode);

            // IT-030: POST /preflight persists report
            var pfResp = await admin.PostAsync("/api/v1/integrations/zoho-bigin/preflight", null);
            Assert.Equal(HttpStatusCode.OK, pfResp.StatusCode);
            var pfDto = await pfResp.Content.ReadFromJsonAsync<ZohoBiginPreflightReportDto>(JsonOpts);
            Assert.True(pfDto!.Passed);

            // IT-031: POST /sync returns 403 for viewer lacking SyncZohoBiginNow
            Assert.Equal(HttpStatusCode.Forbidden, (await viewerOnly.PostAsJsonAsync("/api/v1/integrations/zoho-bigin/sync", new { fullBackfill = true })).StatusCode);

            // IT-032: POST /sync succeeds and updates cached counts
            var syncResp = await admin.PostAsJsonAsync("/api/v1/integrations/zoho-bigin/sync", new { fullBackfill = true });
            Assert.Equal(HttpStatusCode.OK, syncResp.StatusCode);
            var syncDto = await syncResp.Content.ReadFromJsonAsync<ZohoBiginSyncRunResultDto>(JsonOpts);
            Assert.True(syncDto!.Succeeded);
            Assert.True(syncDto.ActiveActivitiesUpserted >= 4);

            var s1 = await (await viewerOnly.GetAsync("/api/v1/integrations/zoho-bigin/status")).Content.ReadFromJsonAsync<ZohoBiginStatusDto>(JsonOpts);
            Assert.Equal(1, s1!.CachedTasksCount);
            Assert.Equal(1, s1.CachedCallsCount);

            // IT-033: DELETE /connection wipes encrypted blobs
            Assert.Equal(HttpStatusCode.OK, (await admin.DeleteAsync("/api/v1/integrations/zoho-bigin/connection")).StatusCode);
            using (var scope = host.Factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
                var row = await db.ZohoBiginConnections.AsNoTracking().SingleAsync();
                Assert.Equal(ZohoBiginConnectionStatus.Disconnected, row.Status);
                Assert.Null(row.EncryptedAccessToken);
                Assert.Null(row.EncryptedRefreshToken);
            }

            // IT-034: POST /preflight returns 404 when disconnected
            Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync("/api/v1/integrations/zoho-bigin/preflight", null)).StatusCode);
        }
    }
}
