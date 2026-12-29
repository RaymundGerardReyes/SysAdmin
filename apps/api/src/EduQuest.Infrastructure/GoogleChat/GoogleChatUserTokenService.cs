using System.Collections.Concurrent;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.GoogleChat;

namespace EduQuest.Infrastructure.GoogleChat;

public sealed record GoogleChatUserAccessToken(
    string AccessToken,
    string GoogleSubject,
    string GoogleEmail,
    string GrantedScopes = "");

public sealed class GoogleChatUserTokenService(
    IGoogleChatConnectionRepository connectionRepository,
    IGoogleChatTokenProtector tokenProtector,
    IGoogleChatOAuthService oauthService,
    TimeProvider timeProvider)
{
    public const string MessageCreateScope = "https://www.googleapis.com/auth/chat.messages.create";
    public const string MessagesFullScope = "https://www.googleapis.com/auth/chat.messages";

    private static readonly ConcurrentDictionary<Guid, SemaphoreSlim> RefreshLocks = new();

    public bool IsEnabled => oauthService.IsEnabled;
    public string? ActiveGcpProjectNumber => oauthService.ActiveGcpProjectNumber;

    public static bool HasMessageWriteScope(string? grantedScopes)
    {
        if (string.IsNullOrWhiteSpace(grantedScopes)) return false;
        var tokens = grantedScopes.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return tokens.Any(s =>
            string.Equals(s, MessageCreateScope, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(s, MessagesFullScope, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(s, "chat.messages.create", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(s, "chat.messages", StringComparison.OrdinalIgnoreCase));
    }

    public async Task<Result<GoogleChatUserAccessToken>> GetValidAccessTokenAsync(
        Guid applicationUserId,
        CancellationToken ct,
        bool requireMessageWriteScope = false)
    {
        if (!oauthService.IsEnabled)
            return Error.PreconditionFailed("GCHAT_INBOX_DISABLED", "Personal Google Chat Inbox is disabled.");

        var conn = await connectionRepository.GetByUserIdAsync(applicationUserId, ct);
        if (conn is null || conn.Status == GoogleChatConnectionStatus.Disconnected)
            return Error.PreconditionFailed("GCHAT_NOT_CONNECTED", "Google Chat is not connected for this user.");
        if (conn.Status == GoogleChatConnectionStatus.ReauthRequired)
            return Error.Unauthorized("GCHAT_REAUTH_REQUIRED", "Google Chat session expired. Please reconnect.");

        if (requireMessageWriteScope && !HasMessageWriteScope(conn.GrantedScopes))
        {
            conn.MarkReauthRequired();
            await connectionRepository.SaveChangesDirectAsync(ct);
            return Error.Unauthorized(
                "GCHAT_WRITE_SCOPE_MISSING",
                "Google Chat connection lacks message-send permission (chat.messages.create). Please reconnect Google Chat to grant write consent.");
        }

        var utcNow = timeProvider.GetUtcNow();
        var accessBlob = conn.GetAccessTokenBlob();
        if (accessBlob is not null &&
            conn.AccessTokenExpiresAtUtc.HasValue &&
            conn.AccessTokenExpiresAtUtc.Value > utcNow.AddMinutes(2))
        {
            var token = await tokenProtector.UnprotectAsync(applicationUserId, "access", accessBlob, ct);
            return new GoogleChatUserAccessToken(token, conn.GoogleSubject, conn.GoogleEmail, conn.GrantedScopes);
        }

        var gate = RefreshLocks.GetOrAdd(applicationUserId, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        try
        {
            conn = await connectionRepository.GetByUserIdAsync(applicationUserId, ct);
            if (conn is null || conn.Status != GoogleChatConnectionStatus.Connected)
                return Error.Unauthorized("GCHAT_REAUTH_REQUIRED", "Google Chat session expired. Please reconnect.");

            var refreshBlob = conn.GetRefreshTokenBlob();
            if (refreshBlob is null)
            {
                conn.MarkReauthRequired();
                await connectionRepository.SaveChangesDirectAsync(ct);
                return Error.Unauthorized("GCHAT_REAUTH_REQUIRED", "Google Chat refresh token is missing. Please reconnect.");
            }

            var refreshToken = await tokenProtector.UnprotectAsync(applicationUserId, "refresh", refreshBlob, ct);
            var refreshed = await oauthService.RefreshAccessTokenAsync(refreshToken, ct);
            if (refreshed.IsFailure)
            {
                if (refreshed.Error.Code == "GCHAT_REAUTH_REQUIRED")
                {
                    conn.MarkReauthRequired();
                    await connectionRepository.SaveChangesDirectAsync(ct);
                }
                return refreshed.Error;
            }

            var protectedAccess = await tokenProtector.ProtectAsync(applicationUserId, "access", refreshed.Value.AccessToken, ct);
            conn.UpdateRefreshedAccessToken(protectedAccess, refreshed.Value.AccessTokenExpiresAtUtc, timeProvider.GetUtcNow());
            await connectionRepository.SaveChangesDirectAsync(ct);
            return new GoogleChatUserAccessToken(refreshed.Value.AccessToken, conn.GoogleSubject, conn.GoogleEmail, conn.GrantedScopes);
        }
        finally
        {
            gate.Release();
        }
    }
}
