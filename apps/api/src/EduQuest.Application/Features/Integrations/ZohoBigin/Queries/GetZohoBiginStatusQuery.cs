using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.ZohoBigin;

namespace EduQuest.Application.Features.Integrations.ZohoBigin;

public sealed record GetZohoBiginStatusQuery : IQuery<ZohoBiginStatusDto>
{
    public string QueryName => "Integrations.GetZohoBiginStatus";
    public string TargetEntityType => nameof(ZohoBiginConnection);
    public string TargetEntityId => ZohoBiginConnection.SingletonKey;
}

public sealed class GetZohoBiginStatusQueryHandler(
    IZohoBiginOAuthService oauthService,
    IZohoBiginConnectionRepository repository)
    : IQueryHandler<GetZohoBiginStatusQuery, ZohoBiginStatusDto>
{
    public async Task<Result<ZohoBiginStatusDto>> HandleAsync(
        GetZohoBiginStatusQuery query,
        CancellationToken ct)
    {
        if (!oauthService.IsEnabled)
        {
            return new ZohoBiginStatusDto(
                IsEnabled: false,
                IsConnected: false,
                Status: "Disabled",
                DataCenter: ZohoBiginDataCenter.Us.ToString(),
                OrgName: null,
                OrgTimeZone: "Asia/Manila",
                LicenseEdition: null,
                ConnectedZohoEmail: null,
                ConnectedProfileName: null,
                IsAdminProfile: false,
                SupportsIfModifiedSince: false,
                GrantedScopes: [],
                ConnectedAtUtc: null,
                LastPreflightAtUtc: null,
                LastActivitySyncAtUtc: null,
                LastDeletedSyncAtUtc: null,
                LastCountReconcileAtUtc: null,
                LastErrorCode: null,
                LastErrorMessage: null,
                CachedTasksCount: 0,
                CachedEventsCount: 0,
                CachedCallsCount: 0,
                CachedNotesCount: 0,
                AuditEventsCount: 0,
                PipelinesCacheCount: 0,
                ContactsCacheCount: 0,
                PreflightSummaryJson: null,
                LastSyncSummaryJson: null,
                OAuthRedirectConfigured: oauthService.IsRedirectConfigured,
                RequiredReadScopes: oauthService.RequiredReadScopes);
        }

        var conn = await repository.GetSingletonAsync(ct);
        var counts = await repository.GetCacheCountsAsync(ct);

        if (conn is null || conn.Status == ZohoBiginConnectionStatus.Disconnected)
        {
            return new ZohoBiginStatusDto(
                IsEnabled: true,
                IsConnected: false,
                Status: conn?.Status.ToString() ?? "NotConnected",
                DataCenter: (conn?.DataCenter ?? ZohoBiginDataCenter.Us).ToString(),
                OrgName: conn?.OrgName,
                OrgTimeZone: conn?.OrgTimeZone ?? "Asia/Manila",
                LicenseEdition: conn?.LicenseEdition,
                ConnectedZohoEmail: conn?.ConnectedZohoEmail,
                ConnectedProfileName: conn?.ConnectedProfileName,
                IsAdminProfile: conn?.IsAdminProfile ?? false,
                SupportsIfModifiedSince: conn?.SupportsIfModifiedSince ?? false,
                GrantedScopes: [],
                ConnectedAtUtc: null,
                LastPreflightAtUtc: conn?.LastPreflightAtUtc,
                LastActivitySyncAtUtc: conn?.LastActivitySyncAtUtc,
                LastDeletedSyncAtUtc: conn?.LastDeletedSyncAtUtc,
                LastCountReconcileAtUtc: conn?.LastCountReconcileAtUtc,
                LastErrorCode: conn?.LastErrorCode,
                LastErrorMessage: conn?.LastErrorMessage,
                CachedTasksCount: counts.TasksCount,
                CachedEventsCount: counts.EventsCount,
                CachedCallsCount: counts.CallsCount,
                CachedNotesCount: counts.NotesCount,
                AuditEventsCount: counts.AuditEventsCount,
                PipelinesCacheCount: counts.PipelinesCount,
                ContactsCacheCount: counts.ContactsCount,
                PreflightSummaryJson: conn?.LastPreflightSummaryJson,
                LastSyncSummaryJson: conn?.LastSyncSummaryJson,
                OAuthRedirectConfigured: oauthService.IsRedirectConfigured,
                RequiredReadScopes: oauthService.RequiredReadScopes);
        }

        var scopes = conn.GrantedScopes.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return new ZohoBiginStatusDto(
            IsEnabled: true,
            IsConnected: conn.Status == ZohoBiginConnectionStatus.Connected || conn.Status == ZohoBiginConnectionStatus.SyncError,
            Status: conn.Status.ToString(),
            DataCenter: conn.DataCenter.ToString(),
            OrgName: conn.OrgName,
            OrgTimeZone: conn.OrgTimeZone,
            LicenseEdition: conn.LicenseEdition,
            ConnectedZohoEmail: conn.ConnectedZohoEmail,
            ConnectedProfileName: conn.ConnectedProfileName,
            IsAdminProfile: conn.IsAdminProfile,
            SupportsIfModifiedSince: conn.SupportsIfModifiedSince,
            GrantedScopes: scopes,
            ConnectedAtUtc: conn.ConnectedAtUtc,
            LastPreflightAtUtc: conn.LastPreflightAtUtc,
            LastActivitySyncAtUtc: conn.LastActivitySyncAtUtc,
            LastDeletedSyncAtUtc: conn.LastDeletedSyncAtUtc,
            LastCountReconcileAtUtc: conn.LastCountReconcileAtUtc,
            LastErrorCode: conn.LastErrorCode,
            LastErrorMessage: conn.LastErrorMessage,
            CachedTasksCount: counts.TasksCount,
            CachedEventsCount: counts.EventsCount,
            CachedCallsCount: counts.CallsCount,
            CachedNotesCount: counts.NotesCount,
            AuditEventsCount: counts.AuditEventsCount,
            PipelinesCacheCount: counts.PipelinesCount,
            ContactsCacheCount: counts.ContactsCount,
            PreflightSummaryJson: conn.LastPreflightSummaryJson,
            LastSyncSummaryJson: conn.LastSyncSummaryJson,
            OAuthRedirectConfigured: oauthService.IsRedirectConfigured,
            RequiredReadScopes: oauthService.RequiredReadScopes);
    }
}
