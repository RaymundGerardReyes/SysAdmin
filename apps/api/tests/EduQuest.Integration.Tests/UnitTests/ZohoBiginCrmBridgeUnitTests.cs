using System.Text.Json;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.ZohoBigin;
using EduQuest.Infrastructure.Reporting.CrmIntelligence;
using EduQuest.Infrastructure.ZohoBigin;
using Microsoft.Extensions.Options;
using Xunit;

namespace EduQuest.Integration.Tests.UnitTests;

public sealed class ZohoBiginCrmBridgeUnitTests
{
    private sealed class InMemoryBiginDataSource(
        ZohoBiginTabularSheetData tasksSheet,
        ZohoBiginTabularSheetData auditSheet,
        ZohoBiginTabularSheetData? scheduleSheet) : IZohoBiginCrmDataSource
    {
        public Task<Result<ZohoBiginTabularSheetData>> BuildTasksSheetAsync(CancellationToken ct) =>
            Task.FromResult(Result.Success(tasksSheet));

        public Task<Result<ZohoBiginTabularSheetData>> BuildAuditSheetAsync(DateOnly s, DateOnly e, CancellationToken ct) =>
            Task.FromResult(Result.Success(auditSheet));

        public Task<Result<ZohoBiginTabularSheetData?>> BuildScheduleSheetAsync(DateOnly s, DateOnly e, CancellationToken ct) =>
            Task.FromResult(Result.Success(scheduleSheet));
    }

    [Fact]
    public async Task ReconstructedBiginAuditAndTasks_FeedUpcomingItinerariesAndTalkKpiEnginesCleanly()
    {
        var now = new DateTimeOffset(2026, 12, 31, 10, 0, 0, TimeSpan.Zero);
        var parents = ZohoBiginParentLookupIndex.FromRecords(
        [
            ZohoBiginParentCacheRecord.Create("Pipelines", "P1", "Metro School Renewal", null, "A1", "Metro High", "Schools", "Renewal", "C1", "Principal Cruz", "Open", now, now)
        ]);

        using var callDoc = JsonDocument.Parse("""
        {
          "id": "C-1",
          "Subject": "Discovery Call with Principal Cruz",
          "Call_Type": "Outbound",
          "Call_Start_Time": "2026-12-30T10:00:00+08:00",
          "$related_module": "Deals",
          "Related_To": { "id": "P1", "name": "Metro School Renewal" },
          "Owner": { "id": "U1", "name": "Ana Reyes" },
          "Created_By": { "id": "U1", "name": "Ana Reyes" },
          "Created_Time": "2026-12-30T10:05:00+08:00",
          "Modified_By": { "id": "U1", "name": "Ana Reyes" },
          "Modified_Time": "2026-12-30T10:05:00+08:00"
        }
        """);

        var (_, auditEvents) = ZohoBiginAuditReconstructor.ProcessActiveRecord("Calls", callDoc.RootElement, null, parents, "Asia/Manila", now);

        var tasksSheet = new ZohoBiginTabularSheetData("Zoho Bigin Live API",
        [
            ["Task Id", "Task Owner", "Subject", "Due Date", "Status", "Related To", "Contact Name", "Description", "Priority", "Reminder", "Repeat", "Tag"],
            ["T-1", "Ana Reyes", "School Visit Metro High", "2027-01-02", "Not Started", "Metro School Renewal", "Principal Cruz", "Bring demo deck", "High", "", "", "Priority"]
        ]);

        var auditRows = new List<IReadOnlyList<string>>
        {
            new[] { "Done By", "Action", "Module", "Record Name", "Related Module", "Related Name", "Account Name", "Audited Time", "Pipeline" }
        };
        foreach (var e in auditEvents)
        {
            auditRows.Add([e.DoneBy, e.Action, e.Module, e.RecordName, e.RelatedModule, e.RelatedName, e.AccountName, e.AuditedTimeLocal, e.Pipeline]);
        }

        var schedSheet = new ZohoBiginTabularSheetData("Zoho Bigin Live Schedule",
        [
            ["Record ID", "Owner", "Activity Type", "Subject", "Scheduled Start", "Status", "Related To"],
            ["T-1", "Ana Reyes", "Task", "School Visit Metro High", "2027-01-02", "Not Started", "Metro School Renewal"]
        ]);

        var ds = new InMemoryBiginDataSource(tasksSheet, new ZohoBiginTabularSheetData("Zoho Bigin GET-Only Audit Ledger", auditRows), schedSheet);
        var opts = Options.Create(new CrmIntelligenceOptions());

        var itinSvc = new CrmItineraryService(opts, TimeProvider.System, null, ds);
        var itinRes = await itinSvc.AnalyzeAsync(new UpcomingItinerariesInput("", [], new DateOnly(2026, 12, 31), new DateOnly(2027, 1, 6), UseZohoBiginLive: true), CancellationToken.None);
        Assert.True(itinRes.IsSuccess);
        Assert.Equal(1, itinRes.Value.UpcomingPlansCount);
        Assert.Equal("Ana Reyes", itinRes.Value.OwnerSections[0].TaskOwner);

        var actSvc = new CrmActivityService(opts, TimeProvider.System, null, ds);
        var actRes = await actSvc.AnalyzeAsync(new CrmActivityAnalysisInput("", [], new DateOnly(2026, 12, 28), 7, new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 7), UseZohoBiginLive: true), CancellationToken.None);
        Assert.True(actRes.IsSuccess);
        Assert.True(actRes.Value.PlanCompleteConfirmed);
        Assert.Equal(1, actRes.Value.TotalDistinctTalkKpiCount);
        Assert.Equal("Ana Reyes", actRes.Value.Actors[0].PersonName);
        Assert.Equal(1, actRes.Value.Actors[0].PlannedCount);

        var xlsxRes = await actSvc.ExportAsync(new CrmActivityAnalysisInput("", [], new DateOnly(2026, 12, 28), 7, new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 7), UseZohoBiginLive: true), CrmBinaryExportFormat.Xlsx, CancellationToken.None);
        Assert.True(xlsxRes.IsSuccess);
        Assert.True(xlsxRes.Value.Content.Length > 100);
    }
}
