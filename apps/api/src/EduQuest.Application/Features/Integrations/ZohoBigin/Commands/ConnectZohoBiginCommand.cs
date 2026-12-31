using System.Text.Json;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.GoogleChat;
using EduQuest.Domain.Integrations.ZohoBigin;
using FluentValidation;

namespace EduQuest.Application.Features.Integrations.ZohoBigin;

public sealed record ConnectZohoBiginCommand(
    Guid ConnectionId,
    Guid ConnectedByUserId,
    ZohoBiginDataCenter DataCenter,
    string GrantedScopes,
    ProtectedTokenBlob EncryptedAccessToken,
    DateTimeOffset AccessTokenExpiresAtUtc,
    ProtectedTokenBlob? EncryptedRefreshToken,
    ZohoBiginPreflightReportDto? PreflightReport,
    string IdempotencyKey)
    : IControlledCommand<ZohoBiginStatusDto>
{
    public string CommandName => "Integrations.ManageZohoBigin";
    public string? TargetEntityType => nameof(ZohoBiginConnection);
    public string? TargetEntityId => ZohoBiginConnection.SingletonKey;
}

public sealed class ConnectZohoBiginCommandValidator : AbstractValidator<ConnectZohoBiginCommand>
{
    public ConnectZohoBiginCommandValidator()
    {
        RuleFor(x => x.ConnectionId).NotEmpty();
        RuleFor(x => x.ConnectedByUserId).NotEmpty();
        RuleFor(x => x.DataCenter).IsInEnum();
        RuleFor(x => x.GrantedScopes).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.EncryptedAccessToken).NotNull();
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class ConnectZohoBiginCommandHandler(
    IZohoBiginConnectionRepository repository,
    IZohoBiginOAuthService oauthService,
    TimeProvider timeProvider)
    : IControlledCommandHandler<ConnectZohoBiginCommand, ZohoBiginStatusDto>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<Result<ZohoBiginStatusDto>> HandleAsync(
        ConnectZohoBiginCommand cmd,
        CancellationToken ct)
    {
        var utcNow = timeProvider.GetUtcNow();
        var existing = await repository.GetSingletonAsync(ct);

        if (existing is null)
        {
            if (cmd.EncryptedRefreshToken is null)
            {
                return Error.Validation(
                    "ZBIGIN_REFRESH_TOKEN_REQUIRED",
                    "Zoho did not return a refresh token. Ensure access_type=offline and prompt=consent (or generate a fresh Self-Client grant token).");
            }

            existing = ZohoBiginConnection.Create(
                cmd.ConnectionId,
                cmd.ConnectedByUserId,
                cmd.DataCenter,
                cmd.GrantedScopes,
                cmd.EncryptedAccessToken,
                cmd.AccessTokenExpiresAtUtc,
                cmd.EncryptedRefreshToken,
                utcNow);
            await repository.AddAsync(existing, ct);
        }
        else
        {
            existing.Reconnect(
                cmd.ConnectedByUserId,
                cmd.DataCenter,
                cmd.GrantedScopes,
                cmd.EncryptedAccessToken,
                cmd.AccessTokenExpiresAtUtc,
                cmd.EncryptedRefreshToken,
                utcNow);
        }

        if (cmd.PreflightReport is not null)
        {
            var pf = cmd.PreflightReport;
            existing.RecordPreflight(
                pf.OrgId,
                pf.OrgName,
                pf.OrgTimeZone,
                pf.LicenseEdition,
                pf.ConnectedZohoUserId,
                pf.ConnectedZohoEmail,
                pf.ConnectedProfileName,
                pf.IsAdminProfile,
                pf.SupportsIfModifiedSince,
                pf.DiscoveredSchemaJson,
                JsonSerializer.Serialize(pf, JsonOptions),
                pf.VerifiedAtUtc);
        }

        var counts = await repository.GetCacheCountsAsync(ct);
        var scopes = existing.GrantedScopes.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return new ZohoBiginStatusDto(
            IsEnabled: oauthService.IsEnabled,
            IsConnected: true,
            Status: existing.Status.ToString(),
            DataCenter: existing.DataCenter.ToString(),
            OrgName: existing.OrgName,
            OrgTimeZone: existing.OrgTimeZone,
            LicenseEdition: existing.LicenseEdition,
            ConnectedZohoEmail: existing.ConnectedZohoEmail,
            ConnectedProfileName: existing.ConnectedProfileName,
            IsAdminProfile: existing.IsAdminProfile,
            SupportsIfModifiedSince: existing.SupportsIfModifiedSince,
            GrantedScopes: scopes,
            ConnectedAtUtc: existing.ConnectedAtUtc,
            LastPreflightAtUtc: existing.LastPreflightAtUtc,
            LastActivitySyncAtUtc: existing.LastActivitySyncAtUtc,
            LastDeletedSyncAtUtc: existing.LastDeletedSyncAtUtc,
            LastCountReconcileAtUtc: existing.LastCountReconcileAtUtc,
            LastErrorCode: existing.LastErrorCode,
            LastErrorMessage: existing.LastErrorMessage,
            CachedTasksCount: counts.TasksCount,
            CachedEventsCount: counts.EventsCount,
            CachedCallsCount: counts.CallsCount,
            CachedNotesCount: counts.NotesCount,
            AuditEventsCount: counts.AuditEventsCount,
            PipelinesCacheCount: counts.PipelinesCount,
            ContactsCacheCount: counts.ContactsCount,
            PreflightSummaryJson: existing.LastPreflightSummaryJson,
            LastSyncSummaryJson: existing.LastSyncSummaryJson,
            OAuthRedirectConfigured: oauthService.IsRedirectConfigured,
            RequiredReadScopes: oauthService.RequiredReadScopes);
    }
}
