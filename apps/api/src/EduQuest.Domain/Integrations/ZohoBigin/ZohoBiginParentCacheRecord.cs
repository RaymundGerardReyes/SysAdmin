namespace EduQuest.Domain.Integrations.ZohoBigin;

/// <summary>
/// Lightweight local cache of Zoho Bigin parent entities (Users, Pipelines, Contacts, Accounts)
/// hydrated via paginated GET requests to eliminate N+1 API credit burn during audit reconstruction.
/// </summary>
public sealed class ZohoBiginParentCacheRecord
{
    private ZohoBiginParentCacheRecord()
    {
        EntityKind = string.Empty;
        BiginRecordId = string.Empty;
        DisplayName = string.Empty;
    }

    public string EntityKind { get; private set; }
    public string BiginRecordId { get; private set; }
    public string DisplayName { get; private set; }
    public string? Email { get; private set; }
    public string? AccountId { get; private set; }
    public string? AccountName { get; private set; }
    public string? PipelineName { get; private set; }
    public string? SubPipelineName { get; private set; }
    public string? ContactId { get; private set; }
    public string? ContactName { get; private set; }
    public string? Stage { get; private set; }
    public DateTimeOffset? BiginModifiedAtUtc { get; private set; }
    public DateTimeOffset SyncedAtUtc { get; private set; }

    public static ZohoBiginParentCacheRecord Create(
        string entityKind,
        string biginRecordId,
        string displayName,
        string? email,
        string? accountId,
        string? accountName,
        string? pipelineName,
        string? subPipelineName,
        string? contactId,
        string? contactName,
        string? stage,
        DateTimeOffset? biginModifiedAtUtc,
        DateTimeOffset syncedAtUtc) =>
        new()
        {
            EntityKind = entityKind.Trim(),
            BiginRecordId = biginRecordId.Trim(),
            DisplayName = (displayName ?? string.Empty).Trim(),
            Email = email?.Trim(),
            AccountId = accountId?.Trim(),
            AccountName = accountName?.Trim(),
            PipelineName = pipelineName?.Trim(),
            SubPipelineName = subPipelineName?.Trim(),
            ContactId = contactId?.Trim(),
            ContactName = contactName?.Trim(),
            Stage = stage?.Trim(),
            BiginModifiedAtUtc = biginModifiedAtUtc,
            SyncedAtUtc = syncedAtUtc
        };

    public void UpdateFrom(
        string displayName,
        string? email,
        string? accountId,
        string? accountName,
        string? pipelineName,
        string? subPipelineName,
        string? contactId,
        string? contactName,
        string? stage,
        DateTimeOffset? biginModifiedAtUtc,
        DateTimeOffset syncedAtUtc)
    {
        DisplayName = (displayName ?? string.Empty).Trim();
        Email = email?.Trim();
        AccountId = accountId?.Trim();
        AccountName = accountName?.Trim();
        PipelineName = pipelineName?.Trim();
        SubPipelineName = subPipelineName?.Trim();
        ContactId = contactId?.Trim();
        ContactName = contactName?.Trim();
        Stage = stage?.Trim();
        BiginModifiedAtUtc = biginModifiedAtUtc;
        SyncedAtUtc = syncedAtUtc;
    }

    public string FormatPipelineLabel()
    {
        var team = PipelineName?.Trim() ?? string.Empty;
        var sub = SubPipelineName?.Trim() ?? string.Empty;
        if (team.Length > 0 && sub.Length > 0 && !string.Equals(team, sub, StringComparison.OrdinalIgnoreCase))
            return $"{team} / {sub}";
        return team.Length > 0 ? team : sub;
    }
}
