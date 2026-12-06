using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.GoogleChat;
using FluentValidation;

namespace EduQuest.Application.Features.Integrations.GoogleChat;

public sealed record GetGoogleChatConnectionStatusQuery() : IQuery<GoogleChatConnectionStatusDto>
{
    public string QueryName => "Integrations.GetGoogleChatConnectionStatus";
    public string? TargetEntityType => nameof(GoogleChatConnection);
}

public sealed class GetGoogleChatConnectionStatusValidator : AbstractValidator<GetGoogleChatConnectionStatusQuery>;

public sealed class GetGoogleChatConnectionStatusHandler(
    IGoogleChatConnectionRepository connectionRepository,
    IApplicationUserRepository userRepository,
    IGoogleChatOAuthService oauthService,
    ICurrentActorContext actorContext)
    : IQueryHandler<GetGoogleChatConnectionStatusQuery, GoogleChatConnectionStatusDto>
{
    public async Task<Result<GoogleChatConnectionStatusDto>> HandleAsync(
        GetGoogleChatConnectionStatusQuery query,
        CancellationToken ct)
    {
        var userId = await userRepository.ResolveActorUserIdAsync(actorContext.ActorId, actorContext.SessionId, ct);
        if (!userId.HasValue)
        {
            return Error.Unauthorized("AUTHZ_ACTOR_UNKNOWN", "Authenticated user could not be resolved.");
        }

        if (!oauthService.IsEnabled)
        {
            return new GoogleChatConnectionStatusDto(
                IsEnabled: false,
                IsConnected: false,
                Status: "Disabled",
                GoogleEmail: null,
                GrantedScopes: [],
                ConnectedAtUtc: null,
                AccessTokenExpiresAtUtc: null);
        }

        var conn = await connectionRepository.GetByUserIdAsync(userId.Value, ct);
        if (conn is null || conn.Status == GoogleChatConnectionStatus.Disconnected)
        {
            return new GoogleChatConnectionStatusDto(
                IsEnabled: oauthService.IsEnabled,
                IsConnected: false,
                Status: GoogleChatConnectionStatus.Disconnected.ToString(),
                GoogleEmail: null,
                GrantedScopes: [],
                ConnectedAtUtc: null,
                AccessTokenExpiresAtUtc: null);
        }

        var scopes = conn.GrantedScopes.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return new GoogleChatConnectionStatusDto(
            IsEnabled: oauthService.IsEnabled,
            IsConnected: conn.Status == GoogleChatConnectionStatus.Connected,
            Status: conn.Status.ToString(),
            GoogleEmail: conn.GoogleEmail,
            GrantedScopes: scopes,
            ConnectedAtUtc: conn.ConnectedAtUtc,
            AccessTokenExpiresAtUtc: conn.AccessTokenExpiresAtUtc);
    }
}
