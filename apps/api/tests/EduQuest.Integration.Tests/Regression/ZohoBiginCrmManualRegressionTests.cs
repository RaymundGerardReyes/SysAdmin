using System.Text;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Application.Features.Reporting.CrmDistribution;
using EduQuest.Application.Features.Reporting.CrmIntelligence;
using EduQuest.Domain.Reporting.CrmDistribution;
using EduQuest.Infrastructure.Reporting.CrmIntelligence;
using Microsoft.Extensions.Options;
using Xunit;

namespace EduQuest.Integration.Tests.Regression;

public sealed class ZohoBiginCrmManualRegressionTests
{
    private static readonly CrmItineraryService ItinSvc = new(Options.Create(new CrmIntelligenceOptions()), TimeProvider.System);
    private static readonly CrmActivityService ActSvc = new(Options.Create(new CrmIntelligenceOptions()), TimeProvider.System);

    private static byte[] Csv(string text) => Encoding.UTF8.GetBytes(text);

    [Theory] // RT-001 .. RT-006
    [InlineData("Not Started", 1, 0, 0)]
    [InlineData("In Progress", 1, 0, 0)]
    [InlineData("Scheduled", 1, 0, 0)]
    [InlineData("Completed", 0, 1, 0)]
    [InlineData("Cancelled", 0, 1, 0)]
    [InlineData("CustomMystery", 0, 0, 1)]
    public void RT001_006_ManualItineraries_StatusClassificationRegression(string status, int expectedInc, int expectedClosed, int expectedUnknown)
    {
        var csv = Csv($"Task Id,Task Owner,Subject,Due Date,Status,Related To\nID-1,Ana Reyes,School Visit,2027-01-02,{status},Metro High\n");
        var res = ItinSvc.Analyze(new UpcomingItinerariesInput("tasks.csv", csv, new DateOnly(2026, 12, 31), new DateOnly(2027, 1, 6)));
        Assert.True(res.IsSuccess);
        Assert.Equal(expectedInc, res.Value.SourceSummary.IncludedRows);
        Assert.Equal(expectedClosed, res.Value.SourceSummary.ClosedRows);
        Assert.Equal(expectedUnknown, res.Value.SourceSummary.UnknownStatusRows);
    }

    [Fact]
    public void RT007_010_ManualItineraries_OmitsTaskId_FlagsBlankOwner_InvalidDate_AndDuplicateId()
    {
        var csv = Csv("Task Id,Task Owner,Subject,Due Date,Status\nDUP-1,Ana Reyes,Visit A,2027-01-02,Not Started\nDUP-1,Ana Reyes,Visit B,2027-01-03,Not Started\nID-3,,Blank Owner,2027-01-02,Open\nID-4,Ben Cruz,Bad Date,not-a-date,Open\n");
        var res = ItinSvc.Analyze(new UpcomingItinerariesInput("tasks.csv", csv, new DateOnly(2026, 12, 31), new DateOnly(2027, 1, 6)));
        Assert.True(res.IsSuccess);
        Assert.Equal(1, res.Value.SourceSummary.DuplicateIdRows);
        Assert.Equal(1, res.Value.SourceSummary.BlankOwnerRows);
        Assert.Equal(1, res.Value.SourceSummary.InvalidDateRows);

        var exportedCsv = ItinSvc.Export(new UpcomingItinerariesInput("tasks.csv", csv, new DateOnly(2026, 12, 31), new DateOnly(2027, 1, 6)), CrmBinaryExportFormat.Csv);
        Assert.True(exportedCsv.IsSuccess);
        Assert.DoesNotContain("DUP-1", Encoding.UTF8.GetString(exportedCsv.Value.Content));
    }

    [Fact]
    public void RT011_013_ManualItineraries_Exclusions_IncludedAllowlist_AndExports()
    {
        var csv = Csv("Task Id,Task Owner,Subject,Due Date,Status\n1,Ana Reyes,Call A,2027-01-02,Open\n2,Exec Bot,Ignore,2027-01-02,Open\n3,Ben Cruz,Demo,2027-01-03,Open\n");
        var input = new UpcomingItinerariesInput("tasks.csv", csv, new DateOnly(2026, 12, 31), new DateOnly(2027, 1, 6), ["Exec Bot"], ["Ana Reyes"], new Dictionary<string, string> { ["Ana Reyes"] = "Field Ops" });
        var res = ItinSvc.Analyze(input);
        Assert.True(res.IsSuccess);
        Assert.Single(res.Value.OwnerSections);
        Assert.Equal("Ana Reyes", res.Value.OwnerSections[0].TaskOwner);

        foreach (var fmt in new[] { CrmBinaryExportFormat.Xlsx, CrmBinaryExportFormat.Csv, CrmBinaryExportFormat.Pdf })
        {
            var exp = ItinSvc.Export(input, fmt);
            Assert.True(exp.IsSuccess);
            Assert.True(exp.Value.Content.Length > 50);
        }
    }

    [Fact]
    public void RT014_017_ManualActivity_15mBurstTalkKpi_VisitAlias_AndRepeatFingerprints()
    {
        var audit = Csv(
            "Done By,Action,Module,Record Name,Related Module,Related Name,Account Name,Audited Time,Pipeline\n" +
            "Ana Reyes,Added,Calls,Call 1,Contacts,Dr Lim,Xavier,2026-12-30 10:00:00,\n" +
            "Ana Reyes,Added,Calls,Call 2,Contacts,Dr Lim,Xavier,2026-12-30 10:10:00,\n" +
            "Ana Reyes,Added,Calls,Call 3,Contacts,Dr Lim,Xavier,2026-12-30 10:35:00,\n" +
            "Ana Reyes,Updated,Events,School Visit Xavier,Accounts,Xavier,Xavier,2026-12-30 11:00:00,\n" +
            "Ana Reyes,Updated,Events,School Visit Xavier,Accounts,Xavier,Xavier,2026-12-30 11:00:00,\n" +
            ",Added,Tasks,Orphan Task,Accounts,Xavier,Xavier,2026-12-30 12:00:00,\n");

        var res = ActSvc.Analyze(new CrmActivityAnalysisInput("audit.csv", audit, new DateOnly(2026, 12, 28), 7, new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 7)));
        Assert.True(res.IsSuccess);
        Assert.Equal(1, res.Value.UnattributedAuditRows);
        var ana = Assert.Single(res.Value.Actors);
        Assert.Equal(3, ana.DistinctTalkKpi); // Call 1 (10:00) + Call 3 (10:35, >15m) + School Visit (11:00)
        Assert.True(ana.RepeatExtras >= 1);
    }

    [Fact]
    public void RT018_020_ManualActivity_OptionalScheduleLoader_AndPersonPdfNotFoundGuard()
    {
        var audit = Csv("Done By,Action,Module,Record Name,Related Module,Related Name,Account Name,Audited Time,Pipeline\nAna Reyes,Added,Calls,Call 1,Accounts,Xavier,Xavier,2026-12-30 10:00:00,\n");
        var sched = Csv("Record ID,Owner,Activity Type,Subject,Scheduled Start,Status,Related To\nS1,Ana Reyes,Visit,Campus Visit,2027-01-05 09:00:00,Open,Xavier\nS2,Ana Reyes,Call,Followup,2027-01-02 10:00:00,Open,Xavier\n");

        var input = new CrmActivityAnalysisInput("audit.csv", audit, new DateOnly(2026, 12, 28), 7, new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 7), 2, "sched.csv", sched, true);
        var res = ActSvc.Analyze(input);
        Assert.True(res.IsSuccess);
        Assert.Equal(2, res.Value.Actors[0].PlannedCount);
        Assert.Equal(1, res.Value.Actors[0].PlannedVisits);
        Assert.Equal(1, res.Value.Actors[0].PlannedCalls);

        var okPdf = ActSvc.Export(input with { SelectedPerson = "Ana Reyes" }, CrmBinaryExportFormat.Pdf);
        Assert.True(okPdf.IsSuccess);
        var badPdf = ActSvc.Export(input with { SelectedPerson = "Ghost User" }, CrmBinaryExportFormat.Pdf);
        Assert.Equal("CRM_ACTOR_NOT_FOUND", badPdf.Error.Code);
    }

    [Fact]
    public void RT021_025_LegacyValidators_StillRequireFilesWhenUseZohoBiginLiveIsFalse()
    {
        var v1 = new AnalyzeUpcomingItinerariesQueryValidator().Validate(new AnalyzeUpcomingItinerariesQuery("", [], new DateOnly(2026, 12, 31), new DateOnly(2027, 1, 6), UseZohoBiginLive: false));
        Assert.False(v1.IsValid);

        var v2 = new AnalyzeCrmActivityLogsQueryValidator().Validate(new AnalyzeCrmActivityLogsQuery("", [], new DateOnly(2026, 12, 28), 7, new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 7), UseZohoBiginLive: false));
        Assert.False(v2.IsValid);

        var emptyFilter = new CrmDistributionFilterSnapshot(null, null, null, null, null, null, 2, false, [], [], new Dictionary<string, string>());
        var v3 = new ForwardCrmReportToChatCommandValidator().Validate(new ForwardCrmReportToChatCommand(CrmReportKind.UpcomingItineraries, "T", "P", "", [], null, null, emptyFilter, [CrmBinaryExportFormat.Xlsx], CrmDeliveryVisibilityMode.RestrictedPortalVaultLink, "spaces/1", ["a@b.com"], false, null, 30, "k1", UseZohoBiginLive: false));
        Assert.False(v3.IsValid);

        var v4 = new CreateCrmAutoSendScheduleCommandValidator().Validate(new CreateCrmAutoSendScheduleCommand("T", "P", CrmReportKind.UpcomingItineraries, CrmScheduleSourceKind.StagedFile, null, null, null, null, null, null, emptyFilter, [CrmBinaryExportFormat.Xlsx], CrmDeliveryVisibilityMode.RestrictedPortalVaultLink, "spaces/1", ["a@b.com"], false, null, CrmScheduleCadence.Daily, 0, new TimeOnly(8, 0), "Asia/Manila", new DateOnly(2026, 12, 31), null, 7, 30, "k2"));
        Assert.False(v4.IsValid);

        var v5 = new CreateCrmAutoSendScheduleCommandValidator().Validate(new CreateCrmAutoSendScheduleCommand("T", "P", CrmReportKind.UpcomingItineraries, CrmScheduleSourceKind.GoogleSheet, null, null, null, null, null, null, emptyFilter, [CrmBinaryExportFormat.Xlsx], CrmDeliveryVisibilityMode.RestrictedPortalVaultLink, "spaces/1", ["a@b.com"], false, null, CrmScheduleCadence.Daily, 0, new TimeOnly(8, 0), "Asia/Manila", new DateOnly(2026, 12, 31), null, 7, 30, "k3"));
        Assert.False(v5.IsValid);
    }
}
