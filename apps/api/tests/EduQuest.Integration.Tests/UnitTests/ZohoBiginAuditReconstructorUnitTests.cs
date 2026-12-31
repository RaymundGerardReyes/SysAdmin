using System.Text.Json;
using EduQuest.Domain.Integrations.ZohoBigin;
using EduQuest.Infrastructure.ZohoBigin;
using Xunit;

namespace EduQuest.Integration.Tests.UnitTests;

public sealed class ZohoBiginAuditReconstructorUnitTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 31, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ProcessActiveRecord_DealsBranch_NormalizesToPipelines_ResolvesAccountAndPipeline_AndEmitsAddedAndUpdated()
    {
        var parents = ZohoBiginParentLookupIndex.FromRecords(
        [
            ZohoBiginParentCacheRecord.Create("Pipelines", "PIPE-1", "Wildlife Safari Package", null, "ACC-1", "Zylker Academy", "Sales - Marketing", "Sales Pipeline Standard", "CON-1", "Reuben Darville", "Proposal", Now, Now)
        ]);

        using var doc = JsonDocument.Parse("""
        {
          "id": "EVT-100",
          "Event_Title": "School Visit Orientation",
          "Start_DateTime": "2026-12-30T10:00:00+08:00",
          "$related_module": "Deals",
          "Related_To": { "id": "PIPE-1", "name": "Wildlife Safari Package" },
          "Owner": { "id": "USR-1", "name": "Patricia Boyle" },
          "Created_By": { "id": "USR-1", "name": "Patricia Boyle" },
          "Created_Time": "2026-12-30T09:00:00+08:00",
          "Modified_By": { "id": "USR-2", "name": "John Smith" },
          "Modified_Time": "2026-12-30T09:20:00+08:00"
        }
        """);

        var (snap, events) = ZohoBiginAuditReconstructor.ProcessActiveRecord("Events", doc.RootElement, null, parents, "Asia/Manila", Now);

        Assert.Equal("Pipelines", snap.RelatedModule);
        Assert.Equal("Wildlife Safari Package", snap.RelatedName);
        Assert.Equal("Zylker Academy", snap.AccountName);
        Assert.Equal("Sales - Marketing / Sales Pipeline Standard", snap.PipelineLabel);
        Assert.Equal("Reuben Darville", snap.ContactName);

        Assert.Equal(2, events.Count);
        Assert.Equal("Added", events[0].Action);
        Assert.Equal("Patricia Boyle", events[0].DoneBy);
        Assert.Equal("2026-12-30 09:00:00", events[0].AuditedTimeLocal);
        Assert.Equal("Updated", events[1].Action);
        Assert.Equal("John Smith", events[1].DoneBy);
        Assert.Equal("2026-12-30 09:20:00", events[1].AuditedTimeLocal);
    }

    [Fact]
    public void ProcessActiveRecord_CallsLegacyWhoWhatKeys_AndContactsBranch_ResolvesAccountName()
    {
        var parents = ZohoBiginParentLookupIndex.FromRecords(
        [
            ZohoBiginParentCacheRecord.Create("Contacts", "CON-9", "Maria Santos", "m@school.edu", "ACC-9", "St. Jude College", null, null, null, null, null, Now, Now)
        ]);

        using var doc = JsonDocument.Parse("""
        {
          "id": "CALL-55",
          "Subject": "Outgoing call to Maria Santos",
          "Call_Type": "Outbound",
          "Call_Status": "Attended Dialled",
          "Call_Start_Time": "2026-12-30T14:00:00+08:00",
          "Who_Id": { "id": "CON-9", "name": "Maria Santos" },
          "Owner": { "id": "USR-1", "name": "Patricia Boyle" },
          "Created_By": { "id": "USR-1", "name": "Patricia Boyle" },
          "Created_Time": "2026-12-30T14:05:00+08:00",
          "Modified_By": { "id": "USR-1", "name": "Patricia Boyle" },
          "Modified_Time": "2026-12-30T14:05:00+08:00"
        }
        """);

        var (snap, events) = ZohoBiginAuditReconstructor.ProcessActiveRecord("Calls", doc.RootElement, null, parents, "Asia/Manila", Now);

        Assert.Equal("Contacts", snap.RelatedModule);
        Assert.Equal("Maria Santos", snap.RelatedName);
        Assert.Equal("St. Jude College", snap.AccountName);
        Assert.Single(events);
        Assert.Equal("Added", events[0].Action);
        Assert.Equal("Calls", events[0].Module);
    }

    [Fact]
    public void ProcessDeletedRecord_PermanentPurgeWithNullFields_HydratesFromArchivedSnapshot()
    {
        var parents = new ZohoBiginParentLookupIndex();
        var archived = ZohoBiginActivitySnapshot.Create(
            "Tasks", "TASK-77", "Follow-up Visit", "USR-1", "Patricia Boyle", "Not Started", "High",
            new DateOnly(2027, 1, 3), null, null, null, null, null, null, null, null,
            "Pipelines", "PIPE-1", "Wildlife Safari Package", "CON-1", "Reuben Darville",
            "Zylker Academy", "Sales - Marketing / Standard", "USR-1", "Patricia Boyle",
            Now.AddDays(-2), "USR-1", "Patricia Boyle", Now.AddDays(-1), Now.AddDays(-1));

        using var doc = JsonDocument.Parse("""
        {
          "id": "TASK-77",
          "type": "permanent",
          "deleted_by": null,
          "display_name": null,
          "created_by": null,
          "deleted_time": "2026-12-31T08:30:00+08:00"
        }
        """);

        var evt = ZohoBiginAuditReconstructor.ProcessDeletedRecord("Tasks", doc.RootElement, archived, parents, "Asia/Manila", Now);

        Assert.NotNull(evt);
        Assert.True(archived.IsDeleted);
        Assert.Equal("Deleted", evt!.Action);
        Assert.Equal("Follow-up Visit", evt.RecordName);
        Assert.Equal("Pipelines", evt.RelatedModule);
        Assert.Equal("Wildlife Safari Package", evt.RelatedName);
        Assert.Equal("Zylker Academy", evt.AccountName);
        Assert.Equal("Sales - Marketing / Standard", evt.Pipeline);
        Assert.Equal("DeletedWithSnapshot", evt.ResolutionSource);
    }
}
