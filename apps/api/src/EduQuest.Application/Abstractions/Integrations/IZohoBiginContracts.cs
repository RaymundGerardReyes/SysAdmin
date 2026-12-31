using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.GoogleChat;
using EduQuest.Domain.Integrations.ZohoBigin;

namespace EduQuest.Application.Abstractions.Integrations;

public sealed record ZohoBiginStatusDto(
    bool IsEnabled,
    bool IsConnected,
    string Status,
    string DataCenter,
    string? OrgName,
    string OrgTimeZone,
    string? LicenseEdition,
    string? ConnectedZohoEmail,
    string? ConnectedProfileName,
    bool IsAdminProfile,
    bool SupportsIfModifiedSince,
    IReadOnlyList<string> GrantedScopes,
    DateTimeOffset? ConnectedAtUtc,
    DateTimeOffset? LastPreflightAtUtc,
    DateTimeOffset? LastActivitySyncAtUtc,
    DateTimeOffset? LastDeletedSyncAtUtc,
    DateTimeOffset? LastCountReconcileAtUtc,
    string? LastErrorCode,
    string? LastErrorMessage,
    int CachedTasksCount,
    int CachedEventsCount,
    int CachedCallsCount,
    int CachedNotesCount,
    int AuditEventsCount,
    int PipelinesCacheCount,
    int ContactsCacheCount,
    string? PreflightSummaryJson,
    string? LastSyncSummaryJson,
    bool OAuthRedirectConfigured,
    IReadOnlyList<string> RequiredReadScopes);

public sealed record ZohoBiginAuthorizeUrlDto(
    string AuthorizeUrl,
    string DataCenter,
    string State,
    IReadOnlyList<string> Scopes);

public sealed record ZohoBiginDisconnectedDto(bool Disconnected);

public sealed record ZohoBiginPreflightCheckItemDto(
    int Step,
    string Name,
    bool Passed,
    bool Warning,
    string Detail);

public sealed record ZohoBiginPreflightReportDto(
    bool Passed,
    bool IsAdminProfile,
    string? OrgId,
    string? OrgName,
    string OrgTimeZone,
    string? LicenseEdition,
    string? ConnectedZohoUserId,
    string? ConnectedZohoEmail,
    string? ConnectedProfileName,
    bool SupportsIfModifiedSince,
    bool CallsUsesLegacyWhoWhatKeys,
    int TeamPipelineCount,
    IReadOnlyList<ZohoBiginPreflightCheckItemDto> Checks,
    DateTimeOffset VerifiedAtUtc,
    string? DiscoveredSchemaJson = null);

public sealed record ZohoBiginSyncRunResultDto(
    bool Succeeded,
    long DurationMs,
    int ApiCallsUsed,
    int PipelinesSynced,
    int ContactsSynced,
    int AccountsSynced,
    int UsersSynced,
    int ActiveActivitiesUpserted,
    int DeletedRecordsProcessed,
    int AuditEventsAppended,
    string? CountDriftSummary,
    string? ErrorMessage,
    DateTimeOffset CompletedAtUtc);

public sealed record ZohoBiginTokenExchangeResult(
    string AccessToken,
    string? RefreshToken,
    DateTimeOffset AccessTokenExpiresAtUtc,
    string? ApiDomain,
    string GrantedScopes);

public sealed record ZohoBiginDiscoveredSchema(
    bool CallsUsesLegacyKeys,
    IReadOnlyList<string> TasksFields,
    IReadOnlyList<string> EventsFields,
    IReadOnlyList<string> CallsFields,
    bool NotesAvailable,
    IReadOnlyList<string> TeamPipelineNames);

public sealed record ZohoBiginCacheCountsDto(
    int TasksCount,
    int EventsCount,
    int CallsCount,
    int NotesCount,
    int AuditEventsCount,
    int PipelinesCount,
    int ContactsCount);

public interface IZohoBiginTokenProtector
{
    Task<ProtectedTokenBlob> ProtectAsync(Guid connectionId, string tokenKind, string plaintext, CancellationToken ct);
    Task<string> UnprotectAsync(Guid connectionId, string tokenKind, ProtectedTokenBlob blob, CancellationToken ct);
}

public interface IZohoBiginOAuthService
{
    bool IsEnabled { get; }
    bool IsRedirectConfigured { get; }
    IReadOnlyList<string> RequiredReadScopes { get; }
    Result<ZohoBiginAuthorizeUrlDto> BuildAuthorizeUrl(ZohoBiginDataCenter dataCenter, string? redirectUriOverride);
    Task<Result<ZohoBiginTokenExchangeResult>> ExchangeAuthorizationCodeAsync(
        ZohoBiginDataCenter dataCenter,
        string authorizationCode,
        string? redirectUriOverride,
        bool isSelfClient,
        CancellationToken ct);
    Task<Result<ZohoBiginTokenExchangeResult>> RefreshAccessTokenAsync(
        ZohoBiginDataCenter dataCenter,
        string refreshToken,
        CancellationToken ct);
    Task RevokeTokenBestEffortAsync(ZohoBiginDataCenter dataCenter, string token, CancellationToken ct);
}

public interface IZohoBiginConnectionRepository
{
    Task<ZohoBiginConnection?> GetSingletonAsync(CancellationToken ct);
    Task AddAsync(ZohoBiginConnection connection, CancellationToken ct);
    Task<ZohoBiginCacheCountsDto> GetCacheCountsAsync(CancellationToken ct);
}

public interface IZohoBiginPreflightVerifier
{
    Task<Result<ZohoBiginPreflightReportDto>> VerifyWithTokenAsync(
        ZohoBiginDataCenter dataCenter,
        string accessToken,
        CancellationToken ct);
    Task<Result<ZohoBiginPreflightReportDto>> VerifyActiveConnectionAsync(CancellationToken ct);
}

public interface IZohoBiginSyncOrchestrator
{
    Task<Result<ZohoBiginSyncRunResultDto>> SyncAsync(bool fullBackfill, CancellationToken ct);
    Task EnsureFreshForScheduledReportAsync(TimeSpan maxAge, CancellationToken ct);
}

public sealed record ZohoBiginTabularSheetData(
    string SourceLabel,
    IReadOnlyList<IReadOnlyList<string>> Rows);

public interface IZohoBiginCrmDataSource
{
    Task<Result<ZohoBiginTabularSheetData>> BuildTasksSheetAsync(CancellationToken ct);
    Task<Result<ZohoBiginTabularSheetData>> BuildAuditSheetAsync(DateOnly activityStart, DateOnly activityEnd, CancellationToken ct);
    Task<Result<ZohoBiginTabularSheetData?>> BuildScheduleSheetAsync(DateOnly planningStart, DateOnly planningEnd, CancellationToken ct);
}
