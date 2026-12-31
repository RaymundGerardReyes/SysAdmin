using System.Text.Json;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Domain.Integrations.ZohoBigin;

namespace EduQuest.Infrastructure.ZohoBigin;

public static class ZohoBiginSyncHelpers
{
    public const string PipelineFields = "Deal_Name,Account_Name,Pipeline,Sub_Pipeline,Stage,Contact_Name,Modified_Time";
    public const string ContactFields = "Full_Name,First_Name,Last_Name,Account_Name,Email,Modified_Time";
    public const string AccountFields = "Account_Name,Modified_Time";

    public static readonly string[] DefaultTasksFields =
    [
        "Subject", "Status", "Priority", "Due_Date", "Closed_Time", "Description",
        "Remind_At", "Recurring_Activity", "Tag", "Related_To", "Owner",
        "Created_By", "Created_Time", "Modified_By", "Modified_Time"
    ];

    public static readonly string[] DefaultEventsFields =
    [
        "Event_Title", "Start_DateTime", "End_DateTime", "Venue", "Description",
        "Remind_At", "Related_To", "Owner", "Created_By", "Created_Time", "Modified_By", "Modified_Time"
    ];

    public static readonly string[] DefaultCallsFieldsV2 =
    [
        "Subject", "Call_Agenda", "Call_Type", "Call_Start_Time", "Call_Duration", "Call_Status",
        "Contact_Name", "Related_To", "Owner", "Created_By", "Created_Time", "Modified_By", "Modified_Time"
    ];

    public static readonly string[] DefaultCallsFieldsLegacy =
    [
        "Subject", "Call_Agenda", "Call_Type", "Call_Start_Time", "Call_Duration", "Call_Status",
        "Who_Id", "What_Id", "Owner", "Created_By", "Created_Time", "Modified_By", "Modified_Time"
    ];

    public static readonly string[] DefaultNotesFields =
    [
        "Note_Title", "Note_Content", "Parent_Id", "Owner", "Created_By", "Created_Time", "Modified_By", "Modified_Time"
    ];

    public static string BuildFieldParam(string module, ZohoBiginDiscoveredSchema? schema)
    {
        var defaults = module switch
        {
            "Tasks" => DefaultTasksFields,
            "Events" => DefaultEventsFields,
            "Calls" => schema?.CallsUsesLegacyKeys == true ? DefaultCallsFieldsLegacy : DefaultCallsFieldsV2,
            "Notes" => DefaultNotesFields,
            _ => DefaultTasksFields
        };

        var discovered = module switch
        {
            "Tasks" => schema?.TasksFields,
            "Events" => schema?.EventsFields,
            "Calls" => schema?.CallsFields,
            _ => null
        };

        if (discovered is not { Count: > 0 })
            return string.Join(',', defaults);

        var set = new HashSet<string>(discovered, StringComparer.OrdinalIgnoreCase);
        var filtered = defaults.Where(set.Contains).ToArray();
        return filtered.Length > 0 ? string.Join(',', filtered) : string.Join(',', defaults);
    }

    public static ZohoBiginParentCacheRecord MapParentRecord(string entityKind, JsonElement el, DateTimeOffset syncedAtUtc)
    {
        var id = ZohoBiginJsonHelpers.Str(el, "id") ?? string.Empty;
        var mod = ZohoBiginJsonHelpers.ParseTimestamp(el, "Modified_Time");

        if (entityKind == "Users")
        {
            var name = ZohoBiginJsonHelpers.Str(el, "full_name") ?? ZohoBiginJsonHelpers.Str(el, "name") ?? string.Empty;
            var email = ZohoBiginJsonHelpers.Str(el, "email");
            return ZohoBiginParentCacheRecord.Create("Users", id, name, email, null, null, null, null, null, null, null, mod, syncedAtUtc);
        }

        if (entityKind == "Pipelines")
        {
            var name = ZohoBiginJsonHelpers.Str(el, "Deal_Name") ?? string.Empty;
            var (accId, accName, _) = ZohoBiginJsonHelpers.Lookup(el, "Account_Name");
            var (_, pipeName, _) = ZohoBiginJsonHelpers.Lookup(el, "Pipeline");
            var subPipe = ZohoBiginJsonHelpers.Str(el, "Sub_Pipeline");
            var (cId, cName, _) = ZohoBiginJsonHelpers.Lookup(el, "Contact_Name");
            var stage = ZohoBiginJsonHelpers.Str(el, "Stage");
            return ZohoBiginParentCacheRecord.Create("Pipelines", id, name, null, accId, accName, pipeName, subPipe, cId, cName, stage, mod, syncedAtUtc);
        }

        if (entityKind == "Contacts")
        {
            var full = ZohoBiginJsonHelpers.Str(el, "Full_Name")
                ?? $"{ZohoBiginJsonHelpers.Str(el, "First_Name")} {ZohoBiginJsonHelpers.Str(el, "Last_Name")}".Trim();
            var email = ZohoBiginJsonHelpers.Str(el, "Email");
            var (accId, accName, _) = ZohoBiginJsonHelpers.Lookup(el, "Account_Name");
            return ZohoBiginParentCacheRecord.Create("Contacts", id, full, email, accId, accName, null, null, null, null, null, mod, syncedAtUtc);
        }

        var accountName = ZohoBiginJsonHelpers.Str(el, "Account_Name") ?? string.Empty;
        return ZohoBiginParentCacheRecord.Create("Accounts", id, accountName, null, id, accountName, null, null, null, null, null, mod, syncedAtUtc);
    }
}
