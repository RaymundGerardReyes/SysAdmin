namespace EduQuest.Domain.Integrations.ZohoBigin;

/// <summary>
/// Current-state snapshot of a Zoho Bigin activity record (Tasks, Events, Calls, Notes).
/// Powers live Upcoming Itineraries, Activity Schedule coverage, and pre-deletion relational hydration.
/// </summary>
public sealed class ZohoBiginActivitySnapshot
{
    private ZohoBiginActivitySnapshot()
    {
        Module = string.Empty;
        BiginRecordId = string.Empty;
        Subject = string.Empty;
    }

    public string Module { get; private set; }
    public string BiginRecordId { get; private set; }
    public string Subject { get; private set; }
    public string? OwnerId { get; private set; }
    public string? OwnerName { get; private set; }
    public string? Status { get; private set; }
    public string? Priority { get; private set; }
    public DateOnly? DueDate { get; private set; }
    public DateTimeOffset? ScheduledStartUtc { get; private set; }
    public DateTimeOffset? ScheduledEndUtc { get; private set; }
    public string? Description { get; private set; }
    public string? ReminderSummary { get; private set; }
    public string? RepeatSummary { get; private set; }
    public string? TagsCsv { get; private set; }
    public string? CallType { get; private set; }
    public string? CallDuration { get; private set; }
    public string? RelatedModule { get; private set; }
    public string? RelatedRecordId { get; private set; }
    public string? RelatedName { get; private set; }
    public string? ContactId { get; private set; }
    public string? ContactName { get; private set; }
    public string? AccountName { get; private set; }
    public string? PipelineLabel { get; private set; }
    public string? CreatedById { get; private set; }
    public string? CreatedByName { get; private set; }
    public DateTimeOffset? CreatedAtUtc { get; private set; }
    public string? ModifiedById { get; private set; }
    public string? ModifiedByName { get; private set; }
    public DateTimeOffset? ModifiedAtUtc { get; private set; }
    public bool IsDeleted { get; private set; }
    public string? DeletionType { get; private set; }
    public string? DeletedByName { get; private set; }
    public DateTimeOffset? DeletedAtUtc { get; private set; }
    public DateTimeOffset LastSyncedAtUtc { get; private set; }

    public static ZohoBiginActivitySnapshot Create(
        string module,
        string biginRecordId,
        string subject,
        string? ownerId,
        string? ownerName,
        string? status,
        string? priority,
        DateOnly? dueDate,
        DateTimeOffset? scheduledStartUtc,
        DateTimeOffset? scheduledEndUtc,
        string? description,
        string? reminderSummary,
        string? repeatSummary,
        string? tagsCsv,
        string? callType,
        string? callDuration,
        string? relatedModule,
        string? relatedRecordId,
        string? relatedName,
        string? contactId,
        string? contactName,
        string? accountName,
        string? pipelineLabel,
        string? createdById,
        string? createdByName,
        DateTimeOffset? createdAtUtc,
        string? modifiedById,
        string? modifiedByName,
        DateTimeOffset? modifiedAtUtc,
        DateTimeOffset syncedAtUtc) =>
        new()
        {
            Module = module.Trim(),
            BiginRecordId = biginRecordId.Trim(),
            Subject = (subject ?? string.Empty).Trim(),
            OwnerId = ownerId?.Trim(),
            OwnerName = ownerName?.Trim(),
            Status = status?.Trim(),
            Priority = priority?.Trim(),
            DueDate = dueDate,
            ScheduledStartUtc = scheduledStartUtc,
            ScheduledEndUtc = scheduledEndUtc,
            Description = description?.Trim(),
            ReminderSummary = reminderSummary?.Trim(),
            RepeatSummary = repeatSummary?.Trim(),
            TagsCsv = tagsCsv?.Trim(),
            CallType = callType?.Trim(),
            CallDuration = callDuration?.Trim(),
            RelatedModule = relatedModule?.Trim(),
            RelatedRecordId = relatedRecordId?.Trim(),
            RelatedName = relatedName?.Trim(),
            ContactId = contactId?.Trim(),
            ContactName = contactName?.Trim(),
            AccountName = accountName?.Trim(),
            PipelineLabel = pipelineLabel?.Trim(),
            CreatedById = createdById?.Trim(),
            CreatedByName = createdByName?.Trim(),
            CreatedAtUtc = createdAtUtc,
            ModifiedById = modifiedById?.Trim(),
            ModifiedByName = modifiedByName?.Trim(),
            ModifiedAtUtc = modifiedAtUtc,
            IsDeleted = false,
            LastSyncedAtUtc = syncedAtUtc
        };

    public void ApplyActiveUpdate(ZohoBiginActivitySnapshot incoming)
    {
        Subject = incoming.Subject;
        OwnerId = incoming.OwnerId;
        OwnerName = incoming.OwnerName;
        Status = incoming.Status;
        Priority = incoming.Priority;
        DueDate = incoming.DueDate;
        ScheduledStartUtc = incoming.ScheduledStartUtc;
        ScheduledEndUtc = incoming.ScheduledEndUtc;
        Description = incoming.Description;
        ReminderSummary = incoming.ReminderSummary;
        RepeatSummary = incoming.RepeatSummary;
        TagsCsv = incoming.TagsCsv;
        CallType = incoming.CallType;
        CallDuration = incoming.CallDuration;
        RelatedModule = incoming.RelatedModule;
        RelatedRecordId = incoming.RelatedRecordId;
        RelatedName = incoming.RelatedName;
        ContactId = incoming.ContactId;
        ContactName = incoming.ContactName;
        AccountName = incoming.AccountName;
        PipelineLabel = incoming.PipelineLabel;
        CreatedById = incoming.CreatedById ?? CreatedById;
        CreatedByName = incoming.CreatedByName ?? CreatedByName;
        CreatedAtUtc = incoming.CreatedAtUtc ?? CreatedAtUtc;
        ModifiedById = incoming.ModifiedById;
        ModifiedByName = incoming.ModifiedByName;
        ModifiedAtUtc = incoming.ModifiedAtUtc;
        IsDeleted = false;
        DeletionType = null;
        DeletedByName = null;
        DeletedAtUtc = null;
        LastSyncedAtUtc = incoming.LastSyncedAtUtc;
    }

    public void MarkDeleted(string deletionType, string? deletedByName, DateTimeOffset deletedAtUtc, DateTimeOffset syncedAtUtc)
    {
        IsDeleted = true;
        DeletionType = deletionType.Trim();
        if (!string.IsNullOrWhiteSpace(deletedByName)) DeletedByName = deletedByName.Trim();
        DeletedAtUtc = deletedAtUtc;
        LastSyncedAtUtc = syncedAtUtc;
    }
}
