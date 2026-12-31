using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Infrastructure.Reporting.CrmIntelligence;
using EduQuest.Integration.Tests.Fixtures;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EduQuest.Integration.Tests.Integrations;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class ZohoBiginCrmBridgeIntegrationTests(PostgresTestFixture fixture)
{
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);

    private static async Task ConnectAndSyncAsync(HttpClient admin)
    {
        using var connReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/integrations/zoho-bigin/connect")
        {
            Content = JsonContent.Create(new { dataCenter = "Us", authorizationCode = "1000.bridge", isSelfClient = true })
        };
        connReq.Headers.Add("X-Requested-With", "XmlHttpRequest");
        Assert.Equal(HttpStatusCode.OK, (await admin.SendAsync(connReq)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsJsonAsync("/api/v1/integrations/zoho-bigin/sync", new { fullBackfill = true })).StatusCode);
    }

    [Fact]
    public async Task IT035_037_LiveItinerariesAnalyze_AndNotConnectedErrorGuard()
    {
        await using var host = new ZohoBiginTestHost(fixture);
        await host.ResetBiginTablesAsync();
        var (admin, _) = await host.CreateAuthedClientAsync(["*"]);
        using (admin)
        {
            // IT-037: Disconnected returns 400
            var failResp = await admin.PostAsJsonAsync("/api/v1/reporting/crm/upcoming-itineraries/analyze", new
            {
                useZohoBiginLive = true, startDate = "2026-12-31", endDate = "2027-01-06"
            });
            Assert.Equal(HttpStatusCode.BadRequest, failResp.StatusCode);

            await ConnectAndSyncAsync(admin);

            // IT-035: Connected returns live grouped itineraries with zero file upload
            var okResp = await admin.PostAsJsonAsync("/api/v1/reporting/crm/upcoming-itineraries/analyze", new
            {
                useZohoBiginLive = true, startDate = "2026-12-31", endDate = "2027-01-06"
            });
            Assert.Equal(HttpStatusCode.OK, okResp.StatusCode);
            var report = await okResp.Content.ReadFromJsonAsync<UpcomingItinerariesReportDto>(JsonOpts);
            Assert.Equal(1, report!.UpcomingPlansCount);
            Assert.Equal("Ana Reyes", report.OwnerSections[0].TaskOwner);
        }
    }

    [Theory] // IT-036 (3 formats)
    [InlineData("xlsx")]
    [InlineData("csv")]
    [InlineData("pdf")]
    public async Task IT036_LiveItinerariesExport_ProducesBinaryArtifactWithoutFileUpload(string format)
    {
        await using var host = new ZohoBiginTestHost(fixture);
        await host.ResetBiginTablesAsync();
        var (admin, _) = await host.CreateAuthedClientAsync(["*"]);
        using (admin)
        {
            await ConnectAndSyncAsync(admin);
            var resp = await admin.PostAsJsonAsync("/api/v1/reporting/crm/upcoming-itineraries/export", new
            {
                useZohoBiginLive = true, startDate = "2026-12-31", endDate = "2027-01-06", format
            });
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            var bytes = await resp.Content.ReadAsByteArrayAsync();
            Assert.True(bytes.Length > 50);
        }
    }

    [Fact]
    public async Task IT038_039_LiveActivityAnalyzeAndExport_ComputesTalkKpiAndAutoConfirmsSchedule()
    {
        await using var host = new ZohoBiginTestHost(fixture);
        await host.ResetBiginTablesAsync();
        var (admin, _) = await host.CreateAuthedClientAsync(["*"]);
        using (admin)
        {
            await ConnectAndSyncAsync(admin);
            var payload = new
            {
                useZohoBiginLive = true, activityStart = "2026-12-28", activityDays = 7,
                planningStart = "2027-01-01", planningEnd = "2027-01-07", lowThreshold = 2
            };
            var resp = await admin.PostAsJsonAsync("/api/v1/reporting/crm/activity-logs/analyze", payload);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            var dto = await resp.Content.ReadFromJsonAsync<CrmActivityReportDto>(JsonOpts);
            Assert.True(dto!.PlanCompleteConfirmed);
            Assert.True(dto.TotalDistinctTalkKpiCount >= 2);
            Assert.Equal("Ana Reyes", dto.Actors[0].PersonName);

            foreach (var fmt in new[] { "xlsx", "csv", "pdf" })
            {
                var exp = await admin.PostAsJsonAsync("/api/v1/reporting/crm/activity-logs/export", new
                {
                    useZohoBiginLive = true, activityStart = "2026-12-28", activityDays = 7,
                    planningStart = "2027-01-01", planningEnd = "2027-01-07", format = fmt, selectedPerson = fmt == "pdf" ? "Ana Reyes" : null
                });
                Assert.Equal(HttpStatusCode.OK, exp.StatusCode);
                Assert.True((await exp.Content.ReadAsByteArrayAsync()).Length > 50);
            }
        }
    }

    [Fact]
    public async Task IT040_044_LiveForward_LiveSchedules_AndScheduledAutoSendRunnerEndToEnd()
    {
        await using var host = new ZohoBiginTestHost(fixture);
        await host.ResetBiginTablesAsync();
        var (admin, _) = await host.CreateAuthedClientAsync(["*"]);
        using (admin)
        {
            await ConnectAndSyncAsync(admin);

            // IT-040: Forward UpcomingItineraries live
            var fwdItin = await admin.PostAsJsonAsync("/api/v1/reporting/crm/forward", new
            {
                reportKind = "UpcomingItineraries", title = "Live Itin", purposeSummary = "Weekly",
                useZohoBiginLive = true,
                filter = new { startDate = "2026-12-31", endDate = "2027-01-06", lowThreshold = 2, planCompleteConfirmed = false, includedActors = Array.Empty<string>(), excludedActors = Array.Empty<string>(), actorPurposes = new Dictionary<string, string>() },
                formats = new[] { "xlsx" }, visibilityMode = "RestrictedPortalVaultLink",
                targetSpaceName = "spaces/AAA", authorizedViewerEmails = new[] { "mgr@eduquest.internal" }, retentionDays = 30
            });
            var fwdBody = await fwdItin.Content.ReadAsStringAsync();
            Assert.True(fwdItin.StatusCode == HttpStatusCode.Created, $"Expected 201 Created, got {(int)fwdItin.StatusCode}: {fwdBody}");

            // IT-041: Forward ActivityLogs live
            var fwdAct = await admin.PostAsJsonAsync("/api/v1/reporting/crm/forward", new
            {
                reportKind = "ActivityLogs", title = "Live Talk KPI", purposeSummary = "Coaching",
                useZohoBiginLive = true,
                filter = new { activityStart = "2026-12-28", activityDays = 7, planningStart = "2027-01-01", planningEnd = "2027-01-07", lowThreshold = 2, planCompleteConfirmed = true, includedActors = Array.Empty<string>(), excludedActors = Array.Empty<string>(), actorPurposes = new Dictionary<string, string>() },
                formats = new[] { "pdf" }, visibilityMode = "DirectMessagePerAuthorizedEmail",
                authorizedViewerEmails = new[] { "mgr@eduquest.internal" }, retentionDays = 30
            });
            Assert.Equal(HttpStatusCode.Created, fwdAct.StatusCode);

            // IT-042: Create ZohoBiginLiveApi schedules (Itineraries + ActivityLogs)
            var schItinResp = await admin.PostAsJsonAsync("/api/v1/reporting/crm/schedules", new
            {
                title = "Auto Live Itin", purposeSummary = "Weekly", reportKind = "UpcomingItineraries",
                sourceKind = "ZohoBiginLiveApi",
                filter = new { lowThreshold = 2, planCompleteConfirmed = false, includedActors = Array.Empty<string>(), excludedActors = Array.Empty<string>(), actorPurposes = new Dictionary<string, string>() },
                formats = new[] { "xlsx" }, visibilityMode = "RestrictedPortalVaultLink", targetSpaceName = "spaces/AAA",
                authorizedViewerEmails = new[] { "mgr@eduquest.internal" }, selfScopePerRecipientDm = false,
                cadence = "Daily", daysOfWeekMask = 0, localSendTime = "08:00", ianaTimeZone = "Asia/Manila",
                effectiveFromDate = "2026-12-31", rollingWindowDays = 7, retentionDays = 30
            });
            Assert.Equal(HttpStatusCode.Created, schItinResp.StatusCode);
            var schItin = await schItinResp.Content.ReadFromJsonAsync<CrmAutoSendScheduleDto>(JsonOpts);

            var schActResp = await admin.PostAsJsonAsync("/api/v1/reporting/crm/schedules", new
            {
                title = "Auto Live Activity", purposeSummary = "Daily", reportKind = "ActivityLogs",
                sourceKind = "ZohoBiginLiveApi",
                filter = new { lowThreshold = 2, planCompleteConfirmed = true, includedActors = Array.Empty<string>(), excludedActors = Array.Empty<string>(), actorPurposes = new Dictionary<string, string>() },
                formats = new[] { "csv" }, visibilityMode = "RestrictedPortalVaultLink", targetSpaceName = "spaces/AAA",
                authorizedViewerEmails = new[] { "mgr@eduquest.internal" }, selfScopePerRecipientDm = false,
                cadence = "Daily", daysOfWeekMask = 0, localSendTime = "08:00", ianaTimeZone = "Asia/Manila",
                effectiveFromDate = "2026-12-31", rollingWindowDays = 7, retentionDays = 30
            });
            Assert.Equal(HttpStatusCode.Created, schActResp.StatusCode);
            var schAct = await schActResp.Content.ReadFromJsonAsync<CrmAutoSendScheduleDto>(JsonOpts);

            // IT-043 & IT-044: Execute CrmScheduledAutoSendRunner for both live Bigin schedules
            using var scope = host.Factory.Services.CreateScope();
            var runner = scope.ServiceProvider.GetRequiredService<CrmScheduledAutoSendRunner>();
            var delItin = await runner.BuildDeliveryForScheduleAsync(schItin!.Id, new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero), CancellationToken.None);
            var delAct = await runner.BuildDeliveryForScheduleAsync(schAct!.Id, new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero), CancellationToken.None);
            Assert.NotNull(delItin);
            Assert.NotNull(delAct);
        }
    }
}
