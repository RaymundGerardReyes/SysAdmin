using EduQuest.Domain.Common;

namespace EduQuest.Domain.Integrations.GoogleChat;

public sealed class GoogleChatConnection : AggregateRoot<Guid>
{
    private GoogleChatConnection(
        Guid id,
        Guid applicationUserId,
        string googleSubject,
        string googleEmail,
        string grantedScopes,
        ProtectedTokenBlob accessToken,
        DateTimeOffset accessTokenExpiresAtUtc,
        ProtectedTokenBlob refreshToken,
        DateTimeOffset utcNow)
        : base(id)
    {
        ApplicationUserId = applicationUserId;
        GoogleSubject = googleSubject;
        GoogleEmail = googleEmail;
        GrantedScopes = grantedScopes;
        EncryptedAccessToken = accessToken.Ciphertext;
        AccessTokenNonce = accessToken.Nonce;
        AccessTokenTag = accessToken.Tag;
        AccessTokenExpiresAtUtc = accessTokenExpiresAtUtc;
        EncryptedRefreshToken = refreshToken.Ciphertext;
        RefreshTokenNonce = refreshToken.Nonce;
        RefreshTokenTag = refreshToken.Tag;
        KeyVersion = refreshToken.KeyVersion;
        Status = GoogleChatConnectionStatus.Connected;
        ConnectedAtUtc = utcNow;
        LastRefreshedAtUtc = utcNow;
    }

    private GoogleChatConnection()
    {
        GoogleSubject = string.Empty;
        GoogleEmail = string.Empty;
        GrantedScopes = string.Empty;
    }

    public Guid ApplicationUserId { get; private set; }
    public string GoogleSubject { get; private set; }
    public string GoogleEmail { get; private set; }
    public string GrantedScopes { get; private set; }
    public byte[]? EncryptedAccessToken { get; private set; }
    public byte[]? AccessTokenNonce { get; private set; }
    public byte[]? AccessTokenTag { get; private set; }
    public DateTimeOffset? AccessTokenExpiresAtUtc { get; private set; }
    public byte[]? EncryptedRefreshToken { get; private set; }
    public byte[]? RefreshTokenNonce { get; private set; }
    public byte[]? RefreshTokenTag { get; private set; }
    public int KeyVersion { get; private set; }
    public GoogleChatConnectionStatus Status { get; private set; }
    public DateTimeOffset ConnectedAtUtc { get; private set; }
    public DateTimeOffset? LastRefreshedAtUtc { get; private set; }
    public DateTimeOffset? DisconnectedAtUtc { get; private set; }

    public static GoogleChatConnection Create(
        Guid applicationUserId,
        string googleSubject,
        string googleEmail,
        string grantedScopes,
        ProtectedTokenBlob accessToken,
        DateTimeOffset accessTokenExpiresAtUtc,
        ProtectedTokenBlob refreshToken,
        DateTimeOffset utcNow)
    {
        if (applicationUserId == Guid.Empty)
            throw new DomainException("GCHAT_USER_REQUIRED", "Application user ID is required.");
        if (string.IsNullOrWhiteSpace(googleSubject))
            throw new DomainException("GCHAT_SUBJECT_REQUIRED", "Google subject is required.");
        if (string.IsNullOrWhiteSpace(googleEmail))
            throw new DomainException("GCHAT_EMAIL_REQUIRED", "Google email is required.");

        return new GoogleChatConnection(
            Guid.CreateVersion7(),
            applicationUserId,
            googleSubject.Trim(),
            googleEmail.Trim().ToLowerInvariant(),
            grantedScopes.Trim(),
            accessToken,
            accessTokenExpiresAtUtc,
            refreshToken,
            utcNow);
    }

    public void Reconnect(
        string googleSubject,
        string googleEmail,
        string grantedScopes,
        ProtectedTokenBlob accessToken,
        DateTimeOffset accessTokenExpiresAtUtc,
        ProtectedTokenBlob? refreshToken,
        DateTimeOffset utcNow)
    {
        if (string.IsNullOrWhiteSpace(googleSubject))
            throw new DomainException("GCHAT_SUBJECT_REQUIRED", "Google subject is required.");
        if (string.IsNullOrWhiteSpace(googleEmail))
            throw new DomainException("GCHAT_EMAIL_REQUIRED", "Google email is required.");
        if (refreshToken is null && (EncryptedRefreshToken is null || EncryptedRefreshToken.Length == 0))
            throw new DomainException("GCHAT_REFRESH_TOKEN_REQUIRED", "Google OAuth refresh token is required on first connect.");

        GoogleSubject = googleSubject.Trim();
        GoogleEmail = googleEmail.Trim().ToLowerInvariant();
        GrantedScopes = grantedScopes.Trim();
        EncryptedAccessToken = accessToken.Ciphertext;
        AccessTokenNonce = accessToken.Nonce;
        AccessTokenTag = accessToken.Tag;
        AccessTokenExpiresAtUtc = accessTokenExpiresAtUtc;
        if (refreshToken is not null)
        {
            EncryptedRefreshToken = refreshToken.Ciphertext;
            RefreshTokenNonce = refreshToken.Nonce;
            RefreshTokenTag = refreshToken.Tag;
            KeyVersion = refreshToken.KeyVersion;
        }
        Status = GoogleChatConnectionStatus.Connected;
        ConnectedAtUtc = utcNow;
        LastRefreshedAtUtc = utcNow;
        DisconnectedAtUtc = null;
    }

    public void UpdateRefreshedAccessToken(
        ProtectedTokenBlob accessToken,
        DateTimeOffset accessTokenExpiresAtUtc,
        DateTimeOffset utcNow)
    {
        EncryptedAccessToken = accessToken.Ciphertext;
        AccessTokenNonce = accessToken.Nonce;
        AccessTokenTag = accessToken.Tag;
        AccessTokenExpiresAtUtc = accessTokenExpiresAtUtc;
        LastRefreshedAtUtc = utcNow;
        Status = GoogleChatConnectionStatus.Connected;
    }

    public void MarkReauthRequired()
    {
        EncryptedAccessToken = null;
        AccessTokenNonce = null;
        AccessTokenTag = null;
        AccessTokenExpiresAtUtc = null;
        Status = GoogleChatConnectionStatus.ReauthRequired;
    }

    public void Disconnect(DateTimeOffset utcNow)
    {
        EncryptedAccessToken = null;
        AccessTokenNonce = null;
        AccessTokenTag = null;
        AccessTokenExpiresAtUtc = null;
        EncryptedRefreshToken = null;
        RefreshTokenNonce = null;
        RefreshTokenTag = null;
        Status = GoogleChatConnectionStatus.Disconnected;
        DisconnectedAtUtc = utcNow;
    }

    public ProtectedTokenBlob? GetAccessTokenBlob() =>
        EncryptedAccessToken is { Length: > 0 } && AccessTokenNonce is { Length: 12 } && AccessTokenTag is { Length: 16 }
            ? ProtectedTokenBlob.Create(EncryptedAccessToken, AccessTokenNonce, AccessTokenTag, KeyVersion)
            : null;

    public ProtectedTokenBlob? GetRefreshTokenBlob() =>
        EncryptedRefreshToken is { Length: > 0 } && RefreshTokenNonce is { Length: 12 } && RefreshTokenTag is { Length: 16 }
            ? ProtectedTokenBlob.Create(EncryptedRefreshToken, RefreshTokenNonce, RefreshTokenTag, KeyVersion)
            : null;
}
