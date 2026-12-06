using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.GoogleChat;

namespace EduQuest.Application.Features.Integrations.GoogleChat;

public sealed record ListGoogleChatMessagesQuery(
    string SpaceId,
    int PageSize = 30,
    string? PageToken = null)
    : IQuery<GoogleChatMessagesPageDto>
{
    public string QueryName => "Integrations.ListGoogleChatMessages";
    public string? TargetEntityType => nameof(GoogleChatConnection);
    public string? TargetEntityId => SpaceId;
}

public sealed class ListGoogleChatMessagesHandler(
    IGoogleChatUserApiClient chatApiClient,
    IApplicationUserRepository userRepository,
    ICurrentActorContext actorContext)
    : IQueryHandler<ListGoogleChatMessagesQuery, GoogleChatMessagesPageDto>
{
    public async Task<Result<GoogleChatMessagesPageDto>> HandleAsync(
        ListGoogleChatMessagesQuery query,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(query.SpaceId))
            return Error.Validation("GCHAT_SPACE_REQUIRED", "Space ID is required.");

        var userId = await userRepository.ResolveActorUserIdAsync(actorContext.ActorId, actorContext.SessionId, ct);
        if (!userId.HasValue)
            return Error.Unauthorized("AUTHZ_ACTOR_UNKNOWN", "Authenticated user could not be resolved.");

        return await chatApiClient.ListMessagesAsync(userId.Value, query.SpaceId.Trim(), query.PageSize, query.PageToken, ct);
    }
}
