namespace EduQuest.Application.Abstractions.Notifications;

public enum GoogleChatMarkupSyntax
{
    Chat = 0,
    Markdown = 1
}

public enum GoogleChatDeliveryOutcome
{
    Delivered = 0,
    NotConfigured = 1,
    InvalidUserResource = 2,
    DirectMessageNotInitialized = 3,
    Forbidden = 4,
    RateLimited = 5,
    TransientFailure = 6,
    AuthenticationFailed = 7
}

public sealed record GoogleChatCredentialNoticeRequest(
    Guid RequestId,
    string RecipientChatUserResourceName,
    string? KnownDirectMessageSpaceName,
    string RecipientDisplayName,
    string ServiceName,
    string AccountIdentifier,
    string AccessRole,
    DateTimeOffset ExpiresAtUtc,
    string PortalReleasePath,
    string? ClientAssignedMessageId = null);

public sealed record GoogleChatSendResult(
    GoogleChatDeliveryOutcome Outcome,
    bool IsRetryable,
    string? SpaceName,
    string? MessageResourceName,
    string? ErrorCode,
    string? SafeErrorMessage);

public interface IGoogleChatNotificationClient
{
    Task<GoogleChatSendResult> SendCredentialReleaseNoticeAsync(
        GoogleChatCredentialNoticeRequest request,
        CancellationToken ct);
}
