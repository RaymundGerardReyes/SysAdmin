using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.GoogleChat;

namespace EduQuest.Domain.Integrations.ZohoBigin;

public sealed class ZohoBiginConnection : AggregateRoot<Guid>
{
    public const string SingletonKey = "default";

    private ZohoBiginConnection(Guid id) : base(id)
    {
        ConnectionKey = SingletonKey;
        OrgTimeZone = "Asia/Manila";
        GrantedScopes = string.Empty;
    }

    private ZohoBiginConnection()
    {
        ConnectionKey = SingletonKey;
        OrgTimeZone = "Asia/Manila";
        GrantedScopes = string.Empty;
    }

    public string ConnectionKey { get; private set; }
    public ZohoBiginDataCenter DataCenter { get; private set; }
    public string? OrgId { get; private set; }
    public string? OrgName { get; private set; }
    public string OrgTimeZone { get; private set; }
    public string? LicenseEdition { get; private set; }
    public Guid ConnectedByUserId { get; private set; }
    public string? ConnectedZohoUserId { get; private set; }
    public string? ConnectedZohoEmail { get; private set; }
    public string? ConnectedProfileName { get; private set; }
    public bool IsAdminProfile { get; private set; }
    public string GrantedScopes { get; private set; }
    public byte[]? EncryptedAccessToken { get; private set; }
    public byte[]? AccessTokenNonce { get; private set; }
    public byte[]? AccessTokenTag { get; private set; }
    public DateTimeOffset? AccessTokenExpiresAtUtc { get; private set; }
    public byte[]? EncryptedRefreshToken { get; private set; }
    public byte[]? RefreshTokenNonce { get; private set; }
    public byte[]? RefreshTokenTag { get; private set; }
    public int KeyVersion { get; private set; }
    public ZohoBiginConnectionStatus Status { get; private set; }
    public bool SupportsIfModifiedSince { get; private set; }
    public string? DiscoveredSchemaJson { get; private set; }
    public DateTimeOffset? LastPreflightAtUtc { get; private set; }
    public string? LastPreflightSummaryJson { get; private set; }
    public DateTimeOffset? LastMetadataSyncAtUtc { get; private set; }
    public DateTimeOffset? LastActivitySyncAtUtc { get; private set; }
    public DateTimeOffset? LastDeletedSyncAtUtc { get; private set; }
    public DateTimeOffset? LastCountReconcileAtUtc { get; private set; }
    public string? LastSyncSummaryJson { get; private set; }
    public string? LastErrorCode { get; private set; }
    public string? LastErrorMessage { get; private set; }
    public DateTimeOffset ConnectedAtUtc { get; private set; }
    public DateTimeOffset? LastRefreshedAtUtc { get; private set; }
    public DateTimeOffset? DisconnectedAtUtc { get; private set; }

    public static ZohoBiginConnection Create(
        Guid id,
        Guid connectedByUserId,
        ZohoBiginDataCenter dataCenter,
        string grantedScopes,
        ProtectedTokenBlob accessToken,
        DateTimeOffset accessTokenExpiresAtUtc,
        ProtectedTokenBlob refreshToken,
        DateTimeOffset utcNow)
    {
        if (id == Guid.Empty)
            throw new DomainException("ZBIGIN_ID_REQUIRED", "Connection Id is required.");
        if (connectedByUserId == Guid.Empty)
            throw new DomainException("ZBIGIN_USER_REQUIRED", "ConnectedByUserId is required.");

        var conn = new ZohoBiginConnection(id)
        {
            ConnectionKey = SingletonKey,
            ConnectedByUserId = connectedByUserId,
            DataCenter = dataCenter,
            GrantedScopes = grantedScopes.Trim(),
            EncryptedAccessToken = accessToken.Ciphertext,
            AccessTokenNonce = accessToken.Nonce,
            AccessTokenTag = accessToken.Tag,
            AccessTokenExpiresAtUtc = accessTokenExpiresAtUtc,
            EncryptedRefreshToken = refreshToken.Ciphertext,
            RefreshTokenNonce = refreshToken.Nonce,
            RefreshTokenTag = refreshToken.Tag,
            KeyVersion = refreshToken.KeyVersion,
            Status = ZohoBiginConnectionStatus.Connected,
            ConnectedAtUtc = utcNow,
            LastRefreshedAtUtc = utcNow
        };
        return conn;
    }

    public void Reconnect(
        Guid connectedByUserId,
        ZohoBiginDataCenter dataCenter,
        string grantedScopes,
        ProtectedTokenBlob accessToken,
        DateTimeOffset accessTokenExpiresAtUtc,
        ProtectedTokenBlob? refreshToken,
        DateTimeOffset utcNow)
    {
        if (refreshToken is null && EncryptedRefreshToken is not { Length: > 0 })
            throw new DomainException("ZBIGIN_REFRESH_TOKEN_REQUIRED", "Zoho OAuth refresh token is required on first connect.");

        ConnectedByUserId = connectedByUserId;
        DataCenter = dataCenter;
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
        Status = ZohoBiginConnectionStatus.Connected;
        ConnectedAtUtc = utcNow;
        LastRefreshedAtUtc = utcNow;
        DisconnectedAtUtc = null;
        LastErrorCode = null;
        LastErrorMessage = null;
    }

    public void UpdateAccessToken(ProtectedTokenBlob accessToken, DateTimeOffset expiresAtUtc, DateTimeOffset utcNow)
    {
        EncryptedAccessToken = accessToken.Ciphertext;
        AccessTokenNonce = accessToken.Nonce;
        AccessTokenTag = accessToken.Tag;
        AccessTokenExpiresAtUtc = expiresAtUtc;
        LastRefreshedAtUtc = utcNow;
        if (Status == ZohoBiginConnectionStatus.SyncError)
            Status = ZohoBiginConnectionStatus.Connected;
    }

    public void RecordPreflight(
        string? orgId,
        string? orgName,
        string? orgTimeZone,
        string? licenseEdition,
        string? zohoUserId,
        string? zohoEmail,
        string? profileName,
        bool isAdminProfile,
        bool supportsIfModifiedSince,
        string? discoveredSchemaJson,
        string? preflightSummaryJson,
        DateTimeOffset utcNow)
    {
        OrgId = orgId?.Trim();
        OrgName = orgName?.Trim();
        if (!string.IsNullOrWhiteSpace(orgTimeZone)) OrgTimeZone = orgTimeZone.Trim();
        LicenseEdition = licenseEdition?.Trim();
        ConnectedZohoUserId = zohoUserId?.Trim();
        ConnectedZohoEmail = zohoEmail?.Trim().ToLowerInvariant();
        ConnectedProfileName = profileName?.Trim();
        IsAdminProfile = isAdminProfile;
        SupportsIfModifiedSince = supportsIfModifiedSince;
        DiscoveredSchemaJson = discoveredSchemaJson;
        LastPreflightSummaryJson = preflightSummaryJson;
        LastPreflightAtUtc = utcNow;
    }

    public void RecordSyncSuccess(
        DateTimeOffset utcNow,
        bool metadataRefreshed,
        bool deletedRefreshed,
        bool countsReconciled,
        string summaryJson)
    {
        LastActivitySyncAtUtc = utcNow;
        if (metadataRefreshed) LastMetadataSyncAtUtc = utcNow;
        if (deletedRefreshed) LastDeletedSyncAtUtc = utcNow;
        if (countsReconciled) LastCountReconcileAtUtc = utcNow;
        LastSyncSummaryJson = summaryJson;
        LastErrorCode = null;
        LastErrorMessage = null;
        Status = ZohoBiginConnectionStatus.Connected;
    }

    public void RecordSyncFailure(string errorCode, string errorMessage)
    {
        LastErrorCode = errorCode.Length > 80 ? errorCode[..80] : errorCode;
        LastErrorMessage = errorMessage.Length > 500 ? errorMessage[..500] : errorMessage;
        Status = ZohoBiginConnectionStatus.SyncError;
    }

    public void MarkNeedsReauthorization(string errorCode, string errorMessage)
    {
        EncryptedAccessToken = null;
        AccessTokenNonce = null;
        AccessTokenTag = null;
        AccessTokenExpiresAtUtc = null;
        LastErrorCode = errorCode.Length > 80 ? errorCode[..80] : errorCode;
        LastErrorMessage = errorMessage.Length > 500 ? errorMessage[..500] : errorMessage;
        Status = ZohoBiginConnectionStatus.NeedsReauthorization;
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
        Status = ZohoBiginConnectionStatus.Disconnected;
        DisconnectedAtUtc = utcNow;
        LastErrorCode = null;
        LastErrorMessage = null;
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
