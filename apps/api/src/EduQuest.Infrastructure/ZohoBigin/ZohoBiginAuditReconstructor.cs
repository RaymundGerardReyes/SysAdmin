using System.Text.Json;
using EduQuest.Domain.Integrations.ZohoBigin;

namespace EduQuest.Infrastructure.ZohoBigin;

public sealed class ZohoBiginParentLookupIndex
{
    public Dictionary<string, ZohoBiginParentCacheRecord> Users { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, ZohoBiginParentCacheRecord> Pipelines { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, ZohoBiginParentCacheRecord> Contacts { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, ZohoBiginParentCacheRecord> Accounts { get; } = new(StringComparer.Ordinal);

    public static ZohoBiginParentLookupIndex FromRecords(IEnumerable<ZohoBiginParentCacheRecord> records)
    {
        var index = new ZohoBiginParentLookupIndex();
        foreach (var r in records)
        {
            switch (r.EntityKind)
            {
                case "Users": index.Users[r.BiginRecordId] = r; break;
                case "Pipelines": index.Pipelines[r.BiginRecordId] = r; break;
                case "Contacts": index.Contacts[r.BiginRecordId] = r; break;
                case "Accounts": index.Accounts[r.BiginRecordId] = r; break;
            }
        }
        return index;
    }

    public string ResolveUserName(string? userId, string? fallbackName)
    {
        if (!string.IsNullOrWhiteSpace(fallbackName)) return fallbackName.Trim();
        if (!string.IsNullOrWhiteSpace(userId) && Users.TryGetValue(userId.Trim(), out var u) && !string.IsNullOrWhiteSpace(u.DisplayName))
            return u.DisplayName;
        return string.Empty;
    }
}

/// <summary>
/// Pure deterministic mapper implementing the Zoho Bigin GET-only 9-column Audit Log reconstruction:
/// - Converts "$related_module": "Deals" -> "Pipelines" and "Companies" -> "Accounts"
/// - Executes the 3-branch parent cache join for Account Name and Pipeline
/// - Synthesizes "Added" (Created_Time) + "Updated" (Modified_Time) + incremental diff rows
/// - Hydrates /deleted rows from archived pre-deletion snapshots even after permanent purge.
/// </summary>
public static class ZohoBiginAuditReconstructor
{
    public static (ZohoBiginActivitySnapshot Snapshot, List<ZohoBiginAuditEvent> NewAuditEvents) ProcessActiveRecord(
        string module,
        JsonElement record,
        ZohoBiginActivitySnapshot? previousSnapshot,
        ZohoBiginParentLookupIndex parents,
        string orgTimeZone,
        DateTimeOffset syncedAtUtc)
    {
        var id = ZohoBiginJsonHelpers.Str(record, "id") ?? string.Empty;
        var subject = ResolveSubject(module, record);
        var (ownerId, ownerName, _) = ZohoBiginJsonHelpers.Lookup(record, "Owner");
        var (createdById, createdByName, _) = ZohoBiginJsonHelpers.Lookup(record, "Created_By");
        var (modifiedById, modifiedByName, _) = ZohoBiginJsonHelpers.Lookup(record, "Modified_By");
        var createdAt = ZohoBiginJsonHelpers.ParseTimestamp(record, "Created_Time");
        var modifiedAt = ZohoBiginJsonHelpers.ParseTimestamp(record, "Modified_Time");

        var resolvedOwner = parents.ResolveUserName(ownerId, ownerName);
        var resolvedCreator = parents.ResolveUserName(createdById, createdByName);
        var resolvedModifier = parents.ResolveUserName(modifiedById, modifiedByName);

        var (relMod, relId, relName, contactId, contactName, accountName, pipelineLabel) =
            ResolveRelations(module, record, parents);

        var dueDate = ZohoBiginJsonHelpers.ParseDateOnly(record, "Due_Date");
        var startUtc = ZohoBiginJsonHelpers.ParseTimestamp(record, "Start_DateTime")
            ?? ZohoBiginJsonHelpers.ParseTimestamp(record, "Call_Start_Time");
        var endUtc = ZohoBiginJsonHelpers.ParseTimestamp(record, "End_DateTime");
        var status = ZohoBiginJsonHelpers.Str(record, "Status") ?? ZohoBiginJsonHelpers.Str(record, "Call_Status");

        var snapshot = ZohoBiginActivitySnapshot.Create(
            module, id, subject, ownerId, resolvedOwner, status,
            ZohoBiginJsonHelpers.Str(record, "Priority"), dueDate, startUtc, endUtc,
            ZohoBiginJsonHelpers.Str(record, "Description") ?? ZohoBiginJsonHelpers.Str(record, "Note_Content") ?? ZohoBiginJsonHelpers.Str(record, "Call_Agenda"),
            ZohoBiginJsonHelpers.FlattenComplex(record, "Remind_At"),
            ZohoBiginJsonHelpers.FlattenComplex(record, "Recurring_Activity"),
            ZohoBiginJsonHelpers.FlattenTags(record),
            ZohoBiginJsonHelpers.Str(record, "Call_Type"),
            ZohoBiginJsonHelpers.Str(record, "Call_Duration"),
            relMod, relId, relName, contactId, contactName, accountName, pipelineLabel,
            createdById, resolvedCreator, createdAt, modifiedById, resolvedModifier, modifiedAt, syncedAtUtc);

        var events = new List<ZohoBiginAuditEvent>(2);

        if (previousSnapshot is null)
        {
            if (createdAt.HasValue)
            {
                var actor = !string.IsNullOrWhiteSpace(resolvedCreator) ? resolvedCreator : resolvedOwner;
                events.Add(ZohoBiginAuditEvent.Create(
                    id, actor, "Added", module, subject, relMod, relName, accountName,
                    createdAt.Value, ZohoBiginJsonHelpers.FormatLocalAuditTime(createdAt.Value, orgTimeZone),
                    pipelineLabel, "LiveActive", syncedAtUtc));
            }

            if (modifiedAt.HasValue && (!createdAt.HasValue || (modifiedAt.Value - createdAt.Value).TotalSeconds > 1.0))
            {
                var actor = !string.IsNullOrWhiteSpace(resolvedModifier) ? resolvedModifier : resolvedOwner;
                events.Add(ZohoBiginAuditEvent.Create(
                    id, actor, "Updated", module, subject, relMod, relName, accountName,
                    modifiedAt.Value, ZohoBiginJsonHelpers.FormatLocalAuditTime(modifiedAt.Value, orgTimeZone),
                    pipelineLabel, "LiveActive", syncedAtUtc));
            }
        }
        else if (modifiedAt.HasValue && (!previousSnapshot.ModifiedAtUtc.HasValue || modifiedAt.Value > previousSnapshot.ModifiedAtUtc.Value))
        {
            var actor = !string.IsNullOrWhiteSpace(resolvedModifier) ? resolvedModifier : resolvedOwner;
            events.Add(ZohoBiginAuditEvent.Create(
                id, actor, "Updated", module, subject, relMod, relName, accountName,
                modifiedAt.Value, ZohoBiginJsonHelpers.FormatLocalAuditTime(modifiedAt.Value, orgTimeZone),
                pipelineLabel, "LiveDiff", syncedAtUtc));
        }

        return (snapshot, events);
    }

    public static ZohoBiginAuditEvent? ProcessDeletedRecord(
        string module,
        JsonElement deletedRecord,
        ZohoBiginActivitySnapshot? archivedSnapshot,
        ZohoBiginParentLookupIndex parents,
        string orgTimeZone,
        DateTimeOffset syncedAtUtc)
    {
        var id = ZohoBiginJsonHelpers.Str(deletedRecord, "id");
        var deletedAt = ZohoBiginJsonHelpers.ParseTimestamp(deletedRecord, "deleted_time");
        if (string.IsNullOrWhiteSpace(id) || !deletedAt.HasValue) return null;

        var delType = ZohoBiginJsonHelpers.Str(deletedRecord, "type") ?? "recycle";
        var (delById, delByName, _) = ZohoBiginJsonHelpers.Lookup(deletedRecord, "deleted_by");
        var resolvedDelBy = parents.ResolveUserName(delById, delByName);
        if (string.IsNullOrWhiteSpace(resolvedDelBy) && !string.IsNullOrWhiteSpace(archivedSnapshot?.DeletedByName))
            resolvedDelBy = archivedSnapshot.DeletedByName;

        var displayName = ZohoBiginJsonHelpers.Str(deletedRecord, "display_name");
        var recordName = !string.IsNullOrWhiteSpace(displayName) ? displayName
            : !string.IsNullOrWhiteSpace(archivedSnapshot?.Subject) ? archivedSnapshot.Subject
            : $"(Purged {module} #{id})";

        var relMod = archivedSnapshot?.RelatedModule ?? string.Empty;
        var relName = archivedSnapshot?.RelatedName ?? string.Empty;
        var accountName = archivedSnapshot?.AccountName ?? string.Empty;
        var pipeline = archivedSnapshot?.PipelineLabel ?? string.Empty;

        archivedSnapshot?.MarkDeleted(delType, resolvedDelBy, deletedAt.Value, syncedAtUtc);

        return ZohoBiginAuditEvent.Create(
            biginRecordId: id,
            doneBy: resolvedDelBy,
            action: "Deleted",
            module: module,
            recordName: recordName,
            relatedModule: relMod,
            relatedName: relName,
            accountName: accountName,
            auditedAtUtc: deletedAt.Value,
            auditedTimeLocal: ZohoBiginJsonHelpers.FormatLocalAuditTime(deletedAt.Value, orgTimeZone),
            pipeline: pipeline,
            resolutionSource: archivedSnapshot is not null ? "DeletedWithSnapshot" : "DeletedWithoutSnapshot",
            recordedAtUtc: syncedAtUtc);
    }

    private static string ResolveSubject(string module, JsonElement record) =>
        module switch
        {
            "Events" => ZohoBiginJsonHelpers.Str(record, "Event_Title") ?? ZohoBiginJsonHelpers.Str(record, "Subject") ?? "(Untitled Event)",
            "Notes" => ZohoBiginJsonHelpers.Str(record, "Note_Title") ?? Truncate(ZohoBiginJsonHelpers.Str(record, "Note_Content"), 120) ?? "(Note)",
            "Calls" => ZohoBiginJsonHelpers.Str(record, "Subject") ?? ZohoBiginJsonHelpers.Str(record, "Call_Agenda") ?? "(Call)",
            _ => ZohoBiginJsonHelpers.Str(record, "Subject") ?? "(Untitled Task)"
        };

    private static (string RelMod, string? RelId, string RelName, string? ContactId, string ContactName, string AccountName, string Pipeline)
        ResolveRelations(string module, JsonElement record, ZohoBiginParentLookupIndex parents)
    {
        var rawMod = ZohoBiginJsonHelpers.Str(record, "$related_module")
            ?? ZohoBiginJsonHelpers.Str(record, "$se_module")
            ?? ZohoBiginJsonHelpers.Str(record, "se_module");
        var relMod = ZohoBiginJsonHelpers.NormalizeRelatedModule(rawMod);

        var (relId, relName, _) = ZohoBiginJsonHelpers.Lookup(record, "Related_To");
        if (string.IsNullOrWhiteSpace(relId) && string.IsNullOrWhiteSpace(relName))
            (relId, relName, _) = ZohoBiginJsonHelpers.Lookup(record, "What_Id");
        if (string.IsNullOrWhiteSpace(relId) && string.IsNullOrWhiteSpace(relName))
            (relId, relName, _) = ZohoBiginJsonHelpers.Lookup(record, "Parent_Id");

        var (contactId, contactName, _) = ZohoBiginJsonHelpers.Lookup(record, "Contact_Name");
        if (string.IsNullOrWhiteSpace(contactId) && string.IsNullOrWhiteSpace(contactName))
            (contactId, contactName, _) = ZohoBiginJsonHelpers.Lookup(record, "Who_Id");

        if (string.IsNullOrWhiteSpace(relMod) && (!string.IsNullOrWhiteSpace(contactId) || !string.IsNullOrWhiteSpace(contactName)))
        {
            relMod = "Contacts";
            relId = contactId;
            relName = contactName;
        }

        string accountName = string.Empty;
        string pipelineLabel = string.Empty;

        // 3-branch deterministic foreign-key resolution against hydrated local parent caches:
        if (string.Equals(relMod, "Accounts", StringComparison.OrdinalIgnoreCase))
        {
            accountName = !string.IsNullOrWhiteSpace(relName) ? relName!
                : (!string.IsNullOrWhiteSpace(relId) && parents.Accounts.TryGetValue(relId, out var acc) ? acc.DisplayName : string.Empty);
        }
        else if (string.Equals(relMod, "Pipelines", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(relId))
        {
            if (parents.Pipelines.TryGetValue(relId, out var pipe))
            {
                pipelineLabel = pipe.FormatPipelineLabel();
                accountName = pipe.AccountName ?? string.Empty;
                if (string.IsNullOrWhiteSpace(contactName) && !string.IsNullOrWhiteSpace(pipe.ContactName))
                {
                    contactId ??= pipe.ContactId;
                    contactName = pipe.ContactName;
                }
                if (string.IsNullOrWhiteSpace(accountName) && !string.IsNullOrWhiteSpace(pipe.ContactId)
                    && parents.Contacts.TryGetValue(pipe.ContactId, out var pipeContact))
                {
                    accountName = pipeContact.AccountName ?? string.Empty;
                }
            }
        }
        else if (string.Equals(relMod, "Contacts", StringComparison.OrdinalIgnoreCase))
        {
            var cid = !string.IsNullOrWhiteSpace(relId) ? relId : contactId;
            contactId ??= cid;
            contactName ??= relName;
            if (!string.IsNullOrWhiteSpace(cid) && parents.Contacts.TryGetValue(cid, out var contact))
                accountName = contact.AccountName ?? string.Empty;
        }

        if (string.IsNullOrWhiteSpace(accountName) && !string.IsNullOrWhiteSpace(contactId)
            && parents.Contacts.TryGetValue(contactId, out var fallbackContact))
        {
            accountName = fallbackContact.AccountName ?? string.Empty;
        }

        return (relMod, relId, relName ?? string.Empty, contactId, contactName ?? string.Empty, accountName, pipelineLabel);
    }

    private static string? Truncate(string? s, int max) =>
        string.IsNullOrWhiteSpace(s) ? null : (s.Length <= max ? s : s[..max]);
}
