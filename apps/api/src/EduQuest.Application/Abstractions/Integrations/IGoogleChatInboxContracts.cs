using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.GoogleChat;

namespace EduQuest.Application.Abstractions.Integrations;

public sealed record GoogleChatConnectionStatusDto(
    bool IsEnabled,
    bool IsConnected,
    string Status,
    string? GoogleEmail,
    IReadOnlyList<string> GrantedScopes,
    DateTimeOffset? ConnectedAtUtc,
    DateTimeOffset? AccessTokenExpiresAtUtc);

public sealed record GoogleChatOAuthExchangeResult(
    string GoogleSubject,
    string GoogleEmail,
    string GrantedScopes,
    string AccessToken,
    string? RefreshToken,
    DateTimeOffset AccessTokenExpiresAtUtc);

public sealed record GoogleChatOAuthRefreshResult(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAtUtc);

public sealed record GoogleChatSpaceDto(
    string SpaceId,
    string SpaceName,
    string DisplayName,
    string SpaceType,
    bool HasUnread,
    DateTimeOffset? LastActiveTimeUtc,
    DateTimeOffset? LastReadTimeUtc,
    string? CounterpartyUserResourceName = null);

public sealed record GoogleChatMessageDto(
    string MessageName,
    string SenderName,
    string SenderDisplayName,
    string Text,
    DateTimeOffset CreateTimeUtc,
    string? ThreadName);

public sealed record GoogleChatSpacesPageDto(
    IReadOnlyList<GoogleChatSpaceDto> Spaces,
    int UnreadSpaceCount,
    string? NextPageToken);

public sealed record GoogleChatMessagesPageDto(
    string SpaceId,
    IReadOnlyList<GoogleChatMessageDto> Messages,
    string? NextPageToken);

public interface IGoogleChatConnectionRepository
{
    Task<GoogleChatConnection?> GetByUserIdAsync(Guid applicationUserId, CancellationToken ct);
    Task AddAsync(GoogleChatConnection connection, CancellationToken ct);
    Task SaveChangesDirectAsync(CancellationToken ct);
}

public interface IGoogleChatTokenProtector
{
    Task<ProtectedTokenBlob> ProtectAsync(Guid applicationUserId, string tokenKind, string plaintext, CancellationToken ct);
    Task<string> UnprotectAsync(Guid applicationUserId, string tokenKind, ProtectedTokenBlob blob, CancellationToken ct);
}

public interface IGoogleChatOAuthService
{
    bool IsEnabled { get; }
    IReadOnlyList<string> RequiredScopes { get; }
    string? ActiveGcpProjectNumber => null;

    Task<Result<GoogleChatOAuthExchangeResult>> ExchangeAuthorizationCodeAsync(
        string authorizationCode,
        CancellationToken ct);

    Task<Result<GoogleChatOAuthRefreshResult>> RefreshAccessTokenAsync(
        string refreshToken,
        CancellationToken ct);

    Task RevokeTokenBestEffortAsync(string token, CancellationToken ct);
}

public interface IGoogleChatUserApiClient
{
    Task<Result<GoogleChatSpacesPageDto>> ListSpacesAsync(
        Guid applicationUserId,
        int pageSize,
        string? pageToken,
        CancellationToken ct);

    Task<Result<GoogleChatMessagesPageDto>> ListMessagesAsync(
        Guid applicationUserId,
        string spaceId,
        int pageSize,
        string? pageToken,
        CancellationToken ct);

    Task<Result<GoogleChatMessageDto>> SendMessageAsync(
        Guid applicationUserId,
        string spaceId,
        string text,
        string? threadName,
        CancellationToken ct,
        string? idempotencyKey = null);

    Task<Result<DateTimeOffset>> MarkSpaceReadAsync(
        Guid applicationUserId,
        string spaceId,
        DateTimeOffset readTimeUtc,
        CancellationToken ct);
}
