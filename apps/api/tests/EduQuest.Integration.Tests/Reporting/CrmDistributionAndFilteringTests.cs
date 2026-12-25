using System.Net;
using System.Text;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Domain.Reporting.CrmDistribution;
using EduQuest.Infrastructure.GoogleChat;
using EduQuest.Infrastructure.Reporting.CrmIntelligence;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace EduQuest.Integration.Tests.Reporting;

public sealed class CrmDistributionAndFilteringTests
{
    [Fact]
    public void UpcomingItineraries_IncludedOwnersFilterAndCsvExport_ShouldScopeOutputAndPreserveFullDiscoveredRoster()
    {
        var csv = string.Join('\n',
        [
            "Task Id,Task Owner,Subject,Due Date,Status,Related To",
            "T-1,Alice Tan,School visit,2026-04-15,Scheduled,=HYPERLINK(\"http://bad\")",
            "T-2,Bob Cruz,Call dean,2026-04-16,Open,Beta College"
        ]);

        var service = new CrmItineraryService(Options.Create(new CrmIntelligenceOptions()), TimeProvider.System);
        var input = new UpcomingItinerariesInput(
            "tasks.csv",
            Encoding.UTF8.GetBytes(csv),
            new DateOnly(2026, 4, 13),
            new DateOnly(2026, 4, 19),
            IncludedOwners: ["Alice Tan"],
            ActorPurposes: new Dictionary<string, string>
            {
                ["Alice Tan"] = "Weekly Field Briefing",
                ["Bob Cruz"] = "Excluded: On Leave"
            });

        var report = service.Analyze(input);
        Assert.True(report.IsSuccess);
        Assert.Single(report.Value.OwnerSections);
        Assert.Equal("Alice Tan", report.Value.OwnerSections[0].TaskOwner);

        // Full discovered roster remains visible so UI can toggle Bob Cruz back on.
        Assert.Equal(2, report.Value.DiscoveredActors.Count);
        Assert.True(report.Value.DiscoveredActors.Single(a => a.CrmName == "Alice Tan").IsIncluded);
        Assert.False(report.Value.DiscoveredActors.Single(a => a.CrmName == "Bob Cruz").IsIncluded);
        Assert.Equal("Excluded: On Leave", report.Value.DiscoveredActors.Single(a => a.CrmName == "Bob Cruz").PurposeTag);

        // CSV export contains only Alice Tan, guards formula injection, and omits Task Id.
        var csvExport = service.Export(input, CrmBinaryExportFormat.Csv);
        Assert.True(csvExport.IsSuccess);
        var text = Encoding.UTF8.GetString(csvExport.Value.Content);
        Assert.Contains("Alice Tan", text);
        Assert.Contains("Weekly Field Briefing", text);
        Assert.Contains("'=HYPERLINK", text);
        Assert.DoesNotContain("Bob Cruz", text);
        Assert.DoesNotContain("Task Id", text);
    }

    [Fact]
    public void CrmScheduleTimeCalculator_ShouldComputeDstSafeIanaNextRunsAndRespectEffectiveUntilDate()
    {
        // Monday 2026-12-28 00:00 UTC == 08:00 Asia/Manila
        var afterUtc = new DateTimeOffset(2026, 12, 27, 12, 0, 0, TimeSpan.Zero);
        var mondayMask = 1 << (int)DayOfWeek.Monday;
        var runs = CrmScheduleTimeCalculator.PreviewUpcomingRunsUtc(
            CrmScheduleCadence.Weekly,
            mondayMask,
            new TimeOnly(8, 0),
            "Asia/Manila",
            new DateOnly(2026, 12, 28),
            new DateOnly(2027, 1, 5),
            afterUtc,
            count: 3);

        Assert.Equal(2, runs.Count);
        Assert.Equal(new DateTimeOffset(2026, 12, 28, 0, 0, 0, TimeSpan.Zero), runs[0]);
        Assert.Equal(new DateTimeOffset(2027, 1, 4, 0, 0, 0, TimeSpan.Zero), runs[1]);
    }

    [Fact]
    public void CrmReportDelivery_IsViewerAuthorized_ShouldEnforceEmailAllowlistAndSenderAndSuperAdmin()
    {
        var delivery = CrmReportDelivery.CreatePending(
            "CRMDEL-00001", null, Guid.NewGuid(), "Admin User", "admin@eduquest.edu.ph",
            CrmReportKind.UpcomingItineraries, "Weekly Itineraries", "Field Briefing", "13 Apr - 19 Apr",
            "[\"Alice Tan\"]", CrmDeliveryVisibilityMode.RestrictedPortalVaultLink, "spaces/AAA",
            null, false, "{}", "report.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            [1, 2, 3], null, ["alice@eduquest.edu.ph"], DateTimeOffset.UtcNow.AddDays(30), DateTimeOffset.UtcNow);

        Assert.True(delivery.IsViewerAuthorized("alice@eduquest.edu.ph", isSuperAdmin: false));
        Assert.True(delivery.IsViewerAuthorized("ALICE@EDUQUEST.EDU.PH", isSuperAdmin: false));
        Assert.True(delivery.IsViewerAuthorized("admin@eduquest.edu.ph", isSuperAdmin: false));
        Assert.True(delivery.IsViewerAuthorized("other@eduquest.edu.ph", isSuperAdmin: true));
        Assert.False(delivery.IsViewerAuthorized("intruder@eduquest.edu.ph", isSuperAdmin: false));
    }

    [Fact]
    public async Task GoogleChatAttachmentUploader_ShouldSendMultipartRelatedUploadAndAttachRefToMessage()
    {
        var captured = new List<(string Url, string ContentType, string Body)>();
        var handler = new StubHttpHandler(async req =>
        {
            var body = req.Content is null ? string.Empty : await req.Content.ReadAsStringAsync();
            captured.Add((req.RequestUri!.ToString(), req.Content?.Headers.ContentType?.ToString() ?? string.Empty, body));

            if (req.RequestUri!.ToString().Contains("attachments:upload", StringComparison.Ordinal))
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        """{"attachmentDataRef":{"resourceName":"spaces/S1/attachments/A1","attachmentUploadToken":"tok-123"}}""",
                        Encoding.UTF8,
                        "application/json")
                };
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"name":"spaces/S1/messages/M1"}""", Encoding.UTF8, "application/json")
            };
        });

        var factory = new StubHttpClientFactory(handler);
        var uploader = new GoogleChatAttachmentUploader(
            factory, null!, null!, NullLogger<GoogleChatAttachmentUploader>.Instance);

        var uploadRes = await uploader.UploadAttachmentAsync(
            "fake-token", "spaces/S1", "itineraries.csv", "text/csv", Encoding.UTF8.GetBytes("a,b\n1,2"), CancellationToken.None);
        Assert.True(uploadRes.IsSuccess);
        Assert.Equal("tok-123", uploadRes.Value.AttachmentUploadToken);

        var msgRes = await uploader.SendMessageWithAttachmentsAsync(
            "fake-token", "spaces/S1", "Hello team", [uploadRes.Value], Guid.Parse("11111111-1111-4111-8111-111111111111"), CancellationToken.None);
        Assert.True(msgRes.IsSuccess);
        Assert.Equal("spaces/S1/messages/M1", msgRes.Value);

        Assert.Equal(2, captured.Count);
        Assert.Contains("uploadType=multipart", captured[0].Url);
        Assert.Contains("multipart/related", captured[0].ContentType);
        Assert.Contains("\"filename\":\"itineraries.csv\"", captured[0].Body);
        Assert.Contains("requestId=11111111-1111-4111-8111-111111111111", captured[1].Url);
        Assert.Contains("tok-123", captured[1].Body);
    }

    private sealed class StubHttpHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            responder(request);
    }

    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) =>
            new(handler, disposeHandler: false)
            {
                BaseAddress = name == "GoogleChatUploadApi"
                    ? new Uri("https://chat.googleapis.com/upload/v1/")
                    : new Uri("https://chat.googleapis.com/v1/")
            };
    }
}
