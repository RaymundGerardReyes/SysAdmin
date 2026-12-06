namespace EduQuest.Infrastructure.GoogleChat;

public sealed class GoogleChatInboxOptions
{
    public const string SectionName = "Integrations:GoogleChatInbox";

    public static readonly string[] DefaultRequiredScopes =
    [
        "openid",
        "email",
        "https://www.googleapis.com/auth/chat.spaces.readonly",
        "https://www.googleapis.com/auth/chat.messages.readonly",
        "https://www.googleapis.com/auth/chat.messages.create",
        "https://www.googleapis.com/auth/chat.memberships.readonly",
        "https://www.googleapis.com/auth/chat.users.readstate"
    ];

    public bool Enabled { get; set; }
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecretVaultRef { get; set; } = "dotenvx://GOOGLE_CHAT_OAUTH_CLIENT_SECRET";
    public string EncryptionKeyVaultRef { get; set; } = "dotenvx://GOOGLE_CHAT_TOKEN_ENCRYPTION_KEY";
    public int KeyVersion { get; set; } = 1;
    public string TokenEndpoint { get; set; } = "https://oauth2.googleapis.com/token";
    public string RevokeEndpoint { get; set; } = "https://oauth2.googleapis.com/revoke";
    public string UserInfoEndpoint { get; set; } = "https://openidconnect.googleapis.com/v1/userinfo";
    public string ChatApiBaseUrl { get; set; } = "https://chat.googleapis.com/v1/";
    public string[] RequiredScopes { get; set; } = DefaultRequiredScopes;
}
