using EduQuest.Application.Abstractions.Notifications;

namespace EduQuest.Infrastructure.GoogleChat;

public sealed class GoogleChatOptions
{
    public const string SectionName = "Integrations:GoogleChat";

    public bool Enabled { get; set; }
    public bool UseApplicationDefaultCredentials { get; set; } = true;
    public string? ServiceAccountJson { get; set; }
    public string? ServiceAccountJsonPath { get; set; }
    public string ApiBaseUrl { get; set; } = "https://chat.googleapis.com/v1/";
    public string PortalBaseUrl { get; set; } = string.Empty;
    public string MarkupSyntax { get; set; } = "MARKUP_SYNTAX_MARKDOWN";

    public bool HasCredentialsConfigured =>
        !string.IsNullOrWhiteSpace(ServiceAccountJson) ||
        !string.IsNullOrWhiteSpace(ServiceAccountJsonPath) ||
        UseApplicationDefaultCredentials;

    public GoogleChatMarkupSyntax ResolveMarkupSyntax() =>
        string.Equals(MarkupSyntax?.Trim(), "MARKUP_SYNTAX_CHAT", StringComparison.OrdinalIgnoreCase)
            ? GoogleChatMarkupSyntax.Chat
            : GoogleChatMarkupSyntax.Markdown;
}
