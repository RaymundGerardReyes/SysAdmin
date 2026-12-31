using System.Text.Json;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Domain.Integrations.ZohoBigin;
using EduQuest.Infrastructure.ZohoBigin;
using Xunit;

namespace EduQuest.Integration.Tests.UnitTests;

public sealed class ZohoBiginReconstructorEdgeUnitTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 31, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void UT021_CompaniesRelatedModule_NormalizesToAccountsAndPopulatesAccountName()
    {
        using var doc = JsonDocument.Parse("""
        {"id":"T1","Subject":"Check in","$related_module":"Companies","Related_To":{"id":"A1","name":"Ateneo Prep"},"Created_By":{"id":"U1","name":"Ana"},"Created_Time":"2026-12-30T08:00:00Z","Modified_Time":"2026-12-30T08:00:00Z"}
        """);
        var (snap, _) = ZohoBiginAuditReconstructor.ProcessActiveRecord("Tasks", doc.RootElement, null, new ZohoBiginParentLookupIndex(), "UTC", Now);
        Assert.Equal("Accounts", snap.RelatedModule);
        Assert.Equal("Ateneo Prep", snap.AccountName);
    }

    [Fact]
    public void UT022_AccountsBranch_FallsBackToAccountsCacheWhenRelatedNameBlank()
    {
        var parents = ZohoBiginParentLookupIndex.FromRecords([ZohoBiginParentCacheRecord.Create("Accounts", "A9", "Cached School", null, "A9", "Cached School", null, null, null, null, null, Now, Now)]);
        using var doc = JsonDocument.Parse("""
        {"id":"T2","Subject":"Visit","$related_module":"Accounts","Related_To":{"id":"A9","name":""},"Created_Time":"2026-12-30T08:00:00Z","Modified_Time":"2026-12-30T08:00:00Z"}
        """);
        var (snap, _) = ZohoBiginAuditReconstructor.ProcessActiveRecord("Tasks", doc.RootElement, null, parents, "UTC", Now);
        Assert.Equal("Cached School", snap.AccountName);
    }

    [Fact]
    public void UT023_DealsBranch_FallsBackToPipelineContactAccountWhenPipelineAccountBlank()
    {
        var parents = ZohoBiginParentLookupIndex.FromRecords(
        [
            ZohoBiginParentCacheRecord.Create("Pipelines", "P2", "Deal X", null, null, null, "TeamA", "SubA", "C2", "Ben", "Open", Now, Now),
            ZohoBiginParentCacheRecord.Create("Contacts", "C2", "Ben", null, "A2", "Contact School", null, null, null, null, null, Now, Now)
        ]);
        using var doc = JsonDocument.Parse("""
        {"id":"T3","Subject":"Demo","$related_module":"Deals","Related_To":{"id":"P2","name":"Deal X"},"Created_Time":"2026-12-30T08:00:00Z","Modified_Time":"2026-12-30T08:00:00Z"}
        """);
        var (snap, _) = ZohoBiginAuditReconstructor.ProcessActiveRecord("Tasks", doc.RootElement, null, parents, "UTC", Now);
        Assert.Equal("Contact School", snap.AccountName);
        Assert.Equal("TeamA / SubA", snap.PipelineLabel);
    }

    [Fact]
    public void UT024_FormatPipelineLabel_DeduplicatesIdenticalTeamAndSubPipeline()
    {
        var same = ZohoBiginParentCacheRecord.Create("Pipelines", "P1", "D", null, null, null, "Sales", "Sales", null, null, null, Now, Now);
        var onlySub = ZohoBiginParentCacheRecord.Create("Pipelines", "P2", "D", null, null, null, null, "Standard", null, null, null, Now, Now);
        Assert.Equal("Sales", same.FormatPipelineLabel());
        Assert.Equal("Standard", onlySub.FormatPipelineLabel());
    }

    [Fact]
    public void UT025_CallsV2Schema_ResolvesContactAccountAndPipelineTogether()
    {
        var parents = ZohoBiginParentLookupIndex.FromRecords([ZohoBiginParentCacheRecord.Create("Pipelines", "P5", "Renewal 2027", null, "A5", "Xavier Academy", "Enterprise", "Renewal", "C5", "Dr. Lim", "Negotiation", Now, Now)]);
        using var doc = JsonDocument.Parse("""
        {"id":"C5","Subject":"Pricing Call","$related_module":"Deals","Related_To":{"id":"P5","name":"Renewal 2027"},"Contact_Name":{"id":"C5","name":"Dr. Lim"},"Created_By":{"id":"U1","name":"Ana"},"Created_Time":"2026-12-30T09:00:00Z","Modified_Time":"2026-12-30T09:00:00Z"}
        """);
        var (snap, _) = ZohoBiginAuditReconstructor.ProcessActiveRecord("Calls", doc.RootElement, null, parents, "UTC", Now);
        Assert.Equal("Dr. Lim", snap.ContactName);
        Assert.Equal("Xavier Academy", snap.AccountName);
        Assert.Equal("Enterprise / Renewal", snap.PipelineLabel);
    }

    [Fact]
    public void UT026_CallsWithOnlyContactName_DefaultsRelatedModuleToContacts()
    {
        var parents = ZohoBiginParentLookupIndex.FromRecords([ZohoBiginParentCacheRecord.Create("Contacts", "C8", "Lea", null, "A8", "Miriam High", null, null, null, null, null, Now, Now)]);
        using var doc = JsonDocument.Parse("""
        {"id":"C8","Subject":"Intro Call","Contact_Name":{"id":"C8","name":"Lea"},"Created_Time":"2026-12-30T09:00:00Z","Modified_Time":"2026-12-30T09:00:00Z"}
        """);
        var (snap, _) = ZohoBiginAuditReconstructor.ProcessActiveRecord("Calls", doc.RootElement, null, parents, "UTC", Now);
        Assert.Equal("Contacts", snap.RelatedModule);
        Assert.Equal("Lea", snap.RelatedName);
        Assert.Equal("Miriam High", snap.AccountName);
    }

    [Fact]
    public void UT027_EventsSubject_UsesEventTitleThenSubjectThenUntitledFallback()
    {
        using var doc = JsonDocument.Parse("""{"id":"E1","Created_Time":"2026-12-30T09:00:00Z","Modified_Time":"2026-12-30T09:00:00Z"}""");
        var (snap, _) = ZohoBiginAuditReconstructor.ProcessActiveRecord("Events", doc.RootElement, null, new ZohoBiginParentLookupIndex(), "UTC", Now);
        Assert.Equal("(Untitled Event)", snap.Subject);
    }

    [Fact]
    public void UT028_NotesModule_TruncatesContentWhenTitleMissingAndResolvesParentId()
    {
        var longNote = new string('N', 150);
        using var doc = JsonDocument.Parse($$"""{"id":"N1","Note_Content":"{{longNote}}","$se_module":"Accounts","Parent_Id":{"id":"A1","name":"North School"},"Created_Time":"2026-12-30T09:00:00Z","Modified_Time":"2026-12-30T09:00:00Z"}""");
        var (snap, _) = ZohoBiginAuditReconstructor.ProcessActiveRecord("Notes", doc.RootElement, null, new ZohoBiginParentLookupIndex(), "UTC", Now);
        Assert.Equal(120, snap.Subject.Length);
        Assert.Equal("North School", snap.AccountName);
    }

    [Fact]
    public void UT029_UnchangedModifiedTimeOnExistingSnapshot_EmitsZeroAuditEvents()
    {
        var t = new DateTimeOffset(2026, 12, 30, 9, 0, 0, TimeSpan.Zero);
        var prev = ZohoBiginActivitySnapshot.Create("Tasks", "T9", "S", null, "Ana", "Open", null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, "Ana", t, null, "Ana", t, t);
        using var doc = JsonDocument.Parse("""{"id":"T9","Subject":"S","Created_Time":"2026-12-30T09:00:00Z","Modified_Time":"2026-12-30T09:00:00Z"}""");
        var (_, events) = ZohoBiginAuditReconstructor.ProcessActiveRecord("Tasks", doc.RootElement, prev, new ZohoBiginParentLookupIndex(), "UTC", Now);
        Assert.Empty(events);
    }

    [Fact]
    public void UT030_NewerModifiedTimeOnExistingSnapshot_EmitsSingleLiveDiffUpdatedEvent()
    {
        var t1 = new DateTimeOffset(2026, 12, 30, 9, 0, 0, TimeSpan.Zero);
        var prev = ZohoBiginActivitySnapshot.Create("Tasks", "T10", "S", null, "Ana", "Open", null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null, "Ana", t1, null, "Ana", t1, t1);
        using var doc = JsonDocument.Parse("""{"id":"T10","Subject":"S","Modified_By":{"id":"U2","name":"Mark"},"Created_Time":"2026-12-30T09:00:00Z","Modified_Time":"2026-12-30T09:30:00Z"}""");
        var (_, events) = ZohoBiginAuditReconstructor.ProcessActiveRecord("Tasks", doc.RootElement, prev, new ZohoBiginParentLookupIndex(), "UTC", Now);
        Assert.Single(events);
        Assert.Equal("Updated", events[0].Action);
        Assert.Equal("Mark", events[0].DoneBy);
        Assert.Equal("LiveDiff", events[0].ResolutionSource);
    }

    [Fact]
    public void UT031_MissingCreatorName_ResolvesFromUsersParentCache()
    {
        var parents = ZohoBiginParentLookupIndex.FromRecords([ZohoBiginParentCacheRecord.Create("Users", "U42", "Carlos Mendoza", "c@eq.edu", null, null, null, null, null, null, null, Now, Now)]);
        using var doc = JsonDocument.Parse("""{"id":"T11","Subject":"Prep","Created_By":{"id":"U42"},"Created_Time":"2026-12-30T09:00:00Z","Modified_Time":"2026-12-30T09:00:00Z"}""");
        var (_, events) = ZohoBiginAuditReconstructor.ProcessActiveRecord("Tasks", doc.RootElement, null, parents, "UTC", Now);
        Assert.Equal("Carlos Mendoza", events[0].DoneBy);
    }

    [Fact]
    public void UT032_DeletedRecycleRecord_PreservesDeletedByAndHydratesAccountAndPipeline()
    {
        var archived = ZohoBiginActivitySnapshot.Create("Calls", "C99", "Old Call", null, "Ana", null, null, null, null, null, null, null, null, null, null, null, "Pipelines", "P1", "Deal 1", null, null, "St. Paul", "Main / Sub", null, "Ana", Now.AddDays(-1), null, "Ana", Now.AddDays(-1), Now);
        using var doc = JsonDocument.Parse("""{"id":"C99","type":"recycle","display_name":"Old Call","deleted_by":{"id":"U9","name":"Admin Joy"},"deleted_time":"2026-12-31T01:00:00Z"}""");
        var evt = ZohoBiginAuditReconstructor.ProcessDeletedRecord("Calls", doc.RootElement, archived, new ZohoBiginParentLookupIndex(), "UTC", Now);
        Assert.Equal("Admin Joy", evt!.DoneBy);
        Assert.Equal("St. Paul", evt.AccountName);
        Assert.Equal("Main / Sub", evt.Pipeline);
    }

    [Fact]
    public void UT033_DeletedWithoutSnapshot_EmitsDeletedWithoutSnapshotResolution()
    {
        using var doc = JsonDocument.Parse("""{"id":"E55","type":"permanent","display_name":null,"deleted_by":null,"deleted_time":"2026-12-31T01:00:00Z"}""");
        var evt = ZohoBiginAuditReconstructor.ProcessDeletedRecord("Events", doc.RootElement, null, new ZohoBiginParentLookupIndex(), "UTC", Now);
        Assert.Equal("DeletedWithoutSnapshot", evt!.ResolutionSource);
        Assert.Contains("E55", evt.RecordName);
    }

    [Fact]
    public void UT034_AuditEventDedupeKey_IsOffsetInvariant()
    {
        var k1 = ZohoBiginAuditEvent.BuildDedupeKey("Tasks", "123", "Added", new DateTimeOffset(2026, 12, 30, 8, 0, 0, TimeSpan.FromHours(8)));
        var k2 = ZohoBiginAuditEvent.BuildDedupeKey("Tasks", "123", "Added", new DateTimeOffset(2026, 12, 30, 0, 0, 0, TimeSpan.Zero));
        Assert.Equal(k1, k2);
    }

    [Fact]
    public void UT035_FormatLocalAuditTime_ConvertsUtcToOrgTimezone()
    {
        var utc = new DateTimeOffset(2026, 12, 30, 1, 15, 30, TimeSpan.Zero);
        Assert.Equal("2026-12-30 09:15:30", ZohoBiginJsonHelpers.FormatLocalAuditTime(utc, "Asia/Manila"));
        Assert.Equal("2026-12-30 01:15:30", ZohoBiginJsonHelpers.FormatLocalAuditTime(utc, "UTC"));
    }

    [Fact]
    public void UT036_BuildFieldParam_FiltersByDiscoveredSchemaAndLegacyCallsKeys()
    {
        var schema = new ZohoBiginDiscoveredSchema(true, ["Subject", "Due_Date"], [], ["Subject", "Who_Id", "What_Id"], true, []);
        Assert.Equal("Subject,Due_Date", ZohoBiginSyncHelpers.BuildFieldParam("Tasks", schema));
        Assert.Equal("Subject,Who_Id,What_Id", ZohoBiginSyncHelpers.BuildFieldParam("Calls", schema));
    }
}
