using EduQuest.Application.Abstractions.Notifications;

namespace EduQuest.Application.Abstractions.Integrations;

public sealed record GoogleChatUserCredentialNoticeRequest(
    Guid IssuerApplicationUserId,
    Guid RequestId,
    string RecipientWorkEmail,
    string? RecipientChatUserResourceName,
    string? KnownDirectMessageSpaceName,
    string RecipientDisplayName,
    string ServiceName,
    string AccountIdentifier,
    string AccessRole,
    DateTimeOffset ExpiresAtUtc,
    string PortalReleasePath,
    string? ClientAssignedMessageId = null);

public sealed record GoogleChatUserSendResult(
    GoogleChatSendResult Delivery,
    string? DiscoveredUserResourceName = null);

public interface IGoogleChatUserCredentialNoticeSender
{
    Task<GoogleChatUserSendResult> SendCredentialReleaseNoticeAsUserAsync(
        GoogleChatUserCredentialNoticeRequest request,
        CancellationToken ct);
}
