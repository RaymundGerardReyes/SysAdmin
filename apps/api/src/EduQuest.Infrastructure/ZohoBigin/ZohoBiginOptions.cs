namespace EduQuest.Infrastructure.ZohoBigin;

public sealed class ZohoBiginOptions
{
    public const string SectionName = "Integrations:ZohoBigin";

    public static readonly string[] DefaultRequiredReadScopes =
    [
        "ZohoBigin.modules.tasks.READ",
        "ZohoBigin.modules.events.READ",
        "ZohoBigin.modules.calls.READ",
        "ZohoBigin.modules.notes.READ",
        "ZohoBigin.modules.pipelines.READ",
        "ZohoBigin.modules.contacts.READ",
        "ZohoBigin.modules.accounts.READ",
        "ZohoBigin.users.READ",
        "ZohoBigin.org.READ",
        "ZohoBigin.settings.modules.READ",
        "ZohoBigin.settings.fields.READ",
        "ZohoBigin.settings.layouts.READ",
        "ZohoBigin.settings.profiles.READ",
        "ZohoSearch.securesearch.READ"
    ];

    public bool Enabled { get; set; }
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecretVaultRef { get; set; } = "dotenvx://ZOHO_BIGIN_OAUTH_CLIENT_SECRET";
    public string EncryptionKeyVaultRef { get; set; } = "dotenvx://ZOHO_BIGIN_TOKEN_ENCRYPTION_KEY";
    public int KeyVersion { get; set; } = 1;
    public string RedirectUri { get; set; } = string.Empty;
    public string DefaultDataCenter { get; set; } = "Us";
    public bool IncludeNotesModule { get; set; } = true;
    public int SyncIntervalMinutes { get; set; } = 15;
    public int DeletedSyncIntervalHours { get; set; } = 6;
    public int MetadataRefreshHours { get; set; } = 24;
    public int MaxConcurrentRequestsFree { get; set; } = 3;
    public int MaxConcurrentRequestsPaid { get; set; } = 6;
    public int RequestTimeoutSeconds { get; set; } = 25;
    public string[] RequiredReadScopes { get; set; } = DefaultRequiredReadScopes;
}
