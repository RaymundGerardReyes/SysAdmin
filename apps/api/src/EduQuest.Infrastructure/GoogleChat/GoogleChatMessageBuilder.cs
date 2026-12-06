using EduQuest.Application.Abstractions.Notifications;
using EduQuest.Domain.Notifications.Deliveries;

namespace EduQuest.Infrastructure.GoogleChat;

/// <summary>
/// Formats Google Chat notifications with documented user mention syntax.
/// Strictly excludes passwords or raw secret material from all message bodies.
/// </summary>
public static class GoogleChatMessageBuilder
{
    public static string FormatUserMention(
        string chatUserResourceName,
        GoogleChatMarkupSyntax markupSyntax)
    {
        if (!EmployeeChatIdentity.IsValidUserResourceName(chatUserResourceName))
        {
            throw new ArgumentException(
                "Google Chat user mention requires canonical numeric 'users/{numeric_id}' format.",
                nameof(chatUserResourceName));
        }

        var normalized = chatUserResourceName.Trim();
        return markupSyntax switch
        {
            GoogleChatMarkupSyntax.Chat => $"<{normalized}>",
            GoogleChatMarkupSyntax.Markdown => $"<chat-user data-user=\"{normalized}\" />",
            _ => $"<chat-user data-user=\"{normalized}\" />"
        };
    }

    public static string BuildCredentialReleaseText(
        GoogleChatCredentialNoticeRequest request,
        string portalBaseUrl,
        GoogleChatMarkupSyntax markupSyntax)
    {
        var mention = FormatUserMention(request.RecipientChatUserResourceName, markupSyntax);
        return BuildMessageBody(mention, request, portalBaseUrl);
    }

    public static string BuildUserAuthCredentialReleaseText(
        GoogleChatCredentialNoticeRequest request,
        string portalBaseUrl)
    {
        var salutation = EmployeeChatIdentity.IsValidUserResourceName(request.RecipientChatUserResourceName)
            ? FormatUserMention(request.RecipientChatUserResourceName, GoogleChatMarkupSyntax.Chat)
            : SanitizeInline(request.RecipientDisplayName);

        if (string.IsNullOrWhiteSpace(salutation))
            salutation = "there";

        return BuildMessageBody(salutation, request, portalBaseUrl);
    }

    private static string BuildMessageBody(
        string salutation,
        GoogleChatCredentialNoticeRequest request,
        string portalBaseUrl)
    {
        var normalizedBase = (portalBaseUrl ?? string.Empty).Trim().TrimEnd('/');
        var normalizedPath = request.PortalReleasePath.StartsWith('/')
            ? request.PortalReleasePath
            : $"/{request.PortalReleasePath}";
        var link = string.IsNullOrWhiteSpace(normalizedBase)
            ? normalizedPath
            : $"{normalizedBase}{normalizedPath}";

        var expiresText = request.ExpiresAtUtc.ToUniversalTime().ToString("yyyy-MM-dd HH:mm 'UTC'");

        return
            $"Hi {salutation}, you have been granted access to *{SanitizeInline(request.ServiceName)}* " +
            $"(Role: {SanitizeInline(request.AccessRole)}, Account: `{SanitizeInline(request.AccountIdentifier)}`).\n" +
            $"Retrieve your one-time protected credential in EduQuest before {expiresText}: {link}\n" +
            "For your security, passwords are never sent in Google Chat. Sign in to EduQuest to view your authorized credential.";
    }

    private static string SanitizeInline(string value) =>
        (value ?? string.Empty).Replace('\r', ' ').Replace('\n', ' ').Trim();
}
