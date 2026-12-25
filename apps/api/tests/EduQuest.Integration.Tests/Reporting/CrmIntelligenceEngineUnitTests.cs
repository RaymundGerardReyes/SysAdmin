using System.Text;
using ClosedXML.Excel;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Infrastructure.Reporting.CrmIntelligence;
using Microsoft.Extensions.Options;
using Xunit;

namespace EduQuest.Integration.Tests.Reporting;

public sealed class CrmIntelligenceEngineUnitTests
{
    private static readonly TimeProvider FixedClock = TimeProvider.System;

    private static CrmItineraryService CreateItineraryService(params string[] configuredExclusions) =>
        new(
            Options.Create(new CrmIntelligenceOptions { ExcludedActors = configuredExclusions }),
            FixedClock);

    private static CrmActivityService CreateActivityService(params string[] configuredExclusions) =>
        new(
            Options.Create(new CrmIntelligenceOptions { ExcludedActors = configuredExclusions }),
            FixedClock);

    [Fact]
    public void UpcomingItineraries_ShouldExcludeConfiguredOwnersBeforeMetrics_FlagDuplicateIds_AndSortAZByDueDate()
    {
        var csv = string.Join('\n',
        [
            "Task Id,Task Owner,Subject,Due Date,Status,Related To,Contact Name,Description,Priority,Reminder,Repeat,Tag",
            "T-001,Zara Cruz,School visit with principal,2026-04-16,Not Started,San Jose Academy,Principal Reyes,Bring brochures,High,09:00,,Field",
            "T-002,Alice Tan,Call admissions team,2026-04-15,In Progress,Metro College,Dean Santos,Discuss renewal,Medium,,,",
            "T-003,Alice Tan,Follow up on proposal,2026-04-14,Open,Metro College,Dean Santos,,Low,,,",
            "T-002,Alice Tan,Duplicate record copy,2026-04-17,Open,Metro College,Dean Santos,,Low,,,",
            "T-004,Excluded Boss,Excluded meeting,2026-04-15,Open,Admin Corp,,,High,,,",
            "T-005,Alice Tan,Closed visit,2026-04-15,Completed,Old School,,,Low,,,",
            "T-006,Alice Tan,Outside window visit,2026-04-28,Open,Future School,,,Low,,,",
            "T-007,Alice Tan,Weird status task,2026-04-15,MysteryState,School X,,,Low,,,",
            "T-008,,Blank owner task,2026-04-15,Open,School Y,,,Low,,,"
        ]);

        var service = CreateItineraryService("Excluded Boss");
        var input = new UpcomingItinerariesInput(
            "bigin-tasks.csv",
            Encoding.UTF8.GetBytes(csv),
            new DateOnly(2026, 4, 13),
            new DateOnly(2026, 4, 19));

        var result = service.Analyze(input);

        Assert.True(result.IsSuccess);
        var report = result.Value;
        Assert.Equal(9, report.SourceSummary.TotalSourceRows);
        Assert.Equal(1, report.SourceSummary.ExcludedOwnerRows);
        Assert.Equal(1, report.SourceSummary.ClosedRows);
        Assert.Equal(1, report.SourceSummary.OutsideWindowRows);
        Assert.Equal(1, report.SourceSummary.UnknownStatusRows);
        Assert.Equal(1, report.SourceSummary.BlankOwnerRows);
        Assert.Equal(1, report.SourceSummary.DuplicateIdRows);
        Assert.Equal(4, report.UpcomingPlansCount);
        Assert.Equal(2, report.TaskOwnerCount);

        // Owners sorted A-Z; Excluded Boss omitted entirely.
        Assert.Equal(["Alice Tan", "Zara Cruz"], report.OwnerSections.Select(s => s.TaskOwner).ToArray());

        // Within Alice Tan, earliest-to-latest Due Date ordering and type classification.
        var alice = report.OwnerSections[0];
        Assert.Equal(3, alice.PlanCount);
        Assert.Equal(new DateOnly(2026, 4, 14), alice.Items[0].DueDate);
        Assert.Equal("Follow-up", alice.Items[0].ItineraryType);
        Assert.Equal("Call", alice.Items[1].ItineraryType);

        var zara = report.OwnerSections[1];
        Assert.Single(zara.Items);
        Assert.Equal("Visit", zara.Items[0].ItineraryType);
        Assert.Contains("Reminder: 09:00", zara.Items[0].Notes);
        Assert.Contains("Tag: Field", zara.Items[0].Notes);

        // Duplicate source record flagged in SourceChecks without exposing Task Id in visible DTO items.
        Assert.Contains(report.SourceChecks, c => c.CheckName == "Duplicate source record");
        Assert.Contains(report.SourceChecks, c => c.CheckName == "Blank Task Owner");
        Assert.Contains(report.SourceChecks, c => c.CheckName == "Unrecognized Status");
    }

    [Fact]
    public void UpcomingItineraries_ExportXlsxAndPdf_ShouldProduceValidOneSheetWorkbookAndPdf()
    {
        var csv = "Task Owner,Subject,Due Date,Status,Related To,Priority\n"
                  + "Mia Lopez,Orientation demo,2026-04-15,Scheduled,North High,High\n";
        var input = new UpcomingItinerariesInput(
            "tasks.csv",
            Encoding.UTF8.GetBytes(csv),
            new DateOnly(2026, 4, 13),
            new DateOnly(2026, 4, 19));

        var service = CreateItineraryService();
        var xlsx = service.Export(input, CrmBinaryExportFormat.Xlsx);
        var pdf = service.Export(input, CrmBinaryExportFormat.Pdf);

        Assert.True(xlsx.IsSuccess);
        Assert.Equal((byte)'P', xlsx.Value.Content[0]);
        Assert.Equal((byte)'K', xlsx.Value.Content[1]);

        using (var wb = new XLWorkbook(new MemoryStream(xlsx.Value.Content)))
        {
            Assert.Single(wb.Worksheets);
            Assert.Equal("Upcoming Itineraries", wb.Worksheets.First().Name);
        }

        Assert.True(pdf.IsSuccess);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(pdf.Value.Content, 0, 4));
    }

    [Fact]
    public void CrmActivity_ShouldApplyTalkKpiRules_15MinBurstDedup_ClarenceVisitAlias_AndPolicyStage()
    {
        var auditCsv = string.Join('\n',
        [
            "Done By,Action,Module,Record Name,Related Module,Related Name,Account Name,Audited Time,Pipeline",
            // 1. Call Added -> counted; Call Updated -> NOT counted
            "Clarence Lim,Added,Calls,Intro Call,Accounts,Alpha School,Alpha School,2026-10-12 09:00:00,Main",
            "Clarence Lim,Updated,Calls,Intro Call,Accounts,Alpha School,Alpha School,2026-10-12 09:05:00,Main",
            // 2. Same Call identity within 15m -> burst deduplicated (0 extra credit); >15m -> 2nd credit
            "Clarence Lim,Added,Calls,Intro Call Retry,Accounts,Alpha School,Alpha School,2026-10-12 09:10:00,Main",
            "Clarence Lim,Added,Calls,Afternoon Call,Accounts,Alpha School,Alpha School,2026-10-12 09:30:00,Main",
            // 3. School-visit alias consolidation on Events within 15m (different Record Name containing standalone 'Visit', same Related Name)
            "Clarence Lim,Added,Events,School Visit Initial,Accounts,Beta Academy,Beta Academy,2026-10-12 10:00:00,Main",
            "Clarence Lim,Updated,Events,Visit Notes Updated,Accounts,Beta Academy,Beta Academy,2026-10-12 10:12:00,Main",
            // 4. Standalone word guard: 'Visited' must NOT trigger Visit rule on a Task
            "Clarence Lim,Updated,Tasks,Revisited Brochure,Accounts,Beta Academy,Beta Academy,2026-10-12 11:00:00,Main",
            // 5. Excluded person must be stripped before metrics
            "Hidden Exec,Added,Calls,Secret Call,Accounts,Gamma School,Gamma School,2026-10-12 11:30:00,Main"
        ]);

        var service = CreateActivityService("Hidden Exec");
        var input = new CrmActivityAnalysisInput(
            AuditFileName: "audit.csv",
            AuditFileContent: Encoding.UTF8.GetBytes(auditCsv),
            ActivityStart: new DateOnly(2026, 10, 12),
            ActivityDays: 7,
            PlanningStart: new DateOnly(2026, 10, 19),
            PlanningEnd: new DateOnly(2026, 10, 25),
            LowThreshold: 2);

        var result = service.Analyze(input);

        Assert.True(result.IsSuccess);
        var report = result.Value;
        Assert.Equal(8, report.OriginalAuditRows);
        Assert.Equal(1, report.ExcludedAuditRows);
        Assert.Equal(7, report.AnalyzedAuditRows);
        Assert.Equal(1, report.PeopleAnalyzedCount);
        Assert.Contains("16.8", report.TargetStageLabel);

        var clarence = Assert.Single(report.Actors);
        Assert.Equal("Clarence Lim", clarence.PersonName);
        // 2 Call bursts (09:00+09:10 collapsed to 1, 09:30 = 2nd) + 1 consolidated School Visit Event (10:00+10:12 collapsed to 1) = 3
        Assert.Equal(3, clarence.DistinctTalkKpi);
        Assert.Equal("No schedule source supplied", clarence.PlanningReviewStatus);

        // Verify 'Revisited Brochure' did not trigger Talk KPI status.
        var revisited = Assert.Single(report.PeriodEvents, e => e.RecordName == "Revisited Brochure");
        Assert.Equal("-", revisited.TalkKpiStatus);
    }

    [Fact]
    public void CrmActivity_ExportXlsxAndSelectedPersonPdf_ShouldSucceedAndRejectUnknownPerson()
    {
        var auditCsv = "Done By,Action,Module,Record Name,Related Module,Related Name,Account Name,Audited Time,Pipeline\n"
                       + "Dana Reyes,Added,Calls,Follow-up Call,Accounts,Delta College,Delta College,2026-11-16 14:00:00,Main\n";
        var scheduleCsv = "Task Id,Task Owner,Subject,Due Date,Status\n"
                          + "S-1,Dana Reyes,Campus Visit,2026-11-26,Scheduled\n";

        var service = CreateActivityService();
        var input = new CrmActivityAnalysisInput(
            AuditFileName: "audit.csv",
            AuditFileContent: Encoding.UTF8.GetBytes(auditCsv),
            ActivityStart: new DateOnly(2026, 11, 16),
            ActivityDays: 7,
            PlanningStart: new DateOnly(2026, 11, 23),
            PlanningEnd: new DateOnly(2026, 11, 29),
            LowThreshold: 2,
            ScheduleFileName: "schedule.csv",
            ScheduleFileContent: Encoding.UTF8.GetBytes(scheduleCsv),
            PlanCompleteConfirmed: true,
            SelectedPerson: "Dana Reyes");

        var analysis = service.Analyze(input);
        Assert.True(analysis.IsSuccess);
        Assert.Contains("24", analysis.Value.TargetStageLabel);
        Assert.Equal("Planned entries recorded", analysis.Value.Actors[0].PlanningReviewStatus);

        var xlsx = service.Export(input, CrmBinaryExportFormat.Xlsx);
        Assert.True(xlsx.IsSuccess);
        using (var wb = new XLWorkbook(new MemoryStream(xlsx.Value.Content)))
        {
            Assert.Contains("Activity Logs", wb.Worksheets.Select(w => w.Name));
            Assert.Contains("Dana Reyes", wb.Worksheets.Select(w => w.Name));
        }

        var pdf = service.Export(input, CrmBinaryExportFormat.Pdf);
        Assert.True(pdf.IsSuccess);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(pdf.Value.Content, 0, 4));

        var missing = service.Export(input with { SelectedPerson = "Nobody Here" }, CrmBinaryExportFormat.Pdf);
        Assert.True(missing.IsFailure);
        Assert.Equal("CRM_ACTOR_NOT_FOUND", missing.Error.Code);
    }
}
