namespace EduQuest.Domain.Integrations.ZohoBigin;

/// <summary>
/// Append-only reconstructed 9-column Zoho Bigin Audit Log event row.
/// DedupeKey enforces idempotent re-polling across background sync cycles.
/// </summary>
public sealed class ZohoBiginAuditEvent
{
    private ZohoBiginAuditEvent()
    {
        DedupeKey = string.Empty;
        BiginRecordId = string.Empty;
        DoneBy = string.Empty;
        Action = string.Empty;
        Module = string.Empty;
        RecordName = string.Empty;
        RelatedModule = string.Empty;
        RelatedName = string.Empty;
        AccountName = string.Empty;
        AuditedTimeLocal = string.Empty;
        Pipeline = string.Empty;
        ResolutionSource = string.Empty;
    }

    public Guid Id { get; private set; }
    public string DedupeKey { get; private set; }
    public string BiginRecordId { get; private set; }
    public string DoneBy { get; private set; }
    public string Action { get; private set; }
    public string Module { get; private set; }
    public string RecordName { get; private set; }
    public string RelatedModule { get; private set; }
    public string RelatedName { get; private set; }
    public string AccountName { get; private set; }
    public DateTimeOffset AuditedAtUtc { get; private set; }
    public string AuditedTimeLocal { get; private set; }
    public string Pipeline { get; private set; }
    public string ResolutionSource { get; private set; }
    public DateTimeOffset RecordedAtUtc { get; private set; }

    public static string BuildDedupeKey(string module, string biginRecordId, string action, DateTimeOffset auditedAtUtc) =>
        $"{module.Trim()}|{biginRecordId.Trim()}|{action.Trim()}|{auditedAtUtc.ToUniversalTime():O}";

    public static ZohoBiginAuditEvent Create(
        string biginRecordId,
        string doneBy,
        string action,
        string module,
        string recordName,
        string relatedModule,
        string relatedName,
        string accountName,
        DateTimeOffset auditedAtUtc,
        string auditedTimeLocal,
        string pipeline,
        string resolutionSource,
        DateTimeOffset recordedAtUtc) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            DedupeKey = BuildDedupeKey(module, biginRecordId, action, auditedAtUtc),
            BiginRecordId = biginRecordId.Trim(),
            DoneBy = (doneBy ?? string.Empty).Trim(),
            Action = action.Trim(),
            Module = module.Trim(),
            RecordName = (recordName ?? string.Empty).Trim(),
            RelatedModule = (relatedModule ?? string.Empty).Trim(),
            RelatedName = (relatedName ?? string.Empty).Trim(),
            AccountName = (accountName ?? string.Empty).Trim(),
            AuditedAtUtc = auditedAtUtc.ToUniversalTime(),
            AuditedTimeLocal = auditedTimeLocal.Trim(),
            Pipeline = (pipeline ?? string.Empty).Trim(),
            ResolutionSource = resolutionSource.Trim(),
            RecordedAtUtc = recordedAtUtc
        };
}
