using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.GoogleChat;

namespace EduQuest.Application.Features.Integrations.GoogleChat;

public sealed record ListGoogleChatSpacesQuery(int PageSize = 25, string? PageToken = null)
    : IQuery<GoogleChatSpacesPageDto>
{
    public string QueryName => "Integrations.ListGoogleChatSpaces";
    public string? TargetEntityType => nameof(GoogleChatConnection);
}

public sealed class ListGoogleChatSpacesHandler(
    IGoogleChatUserApiClient chatApiClient,
    IApplicationUserRepository userRepository,
    ICurrentActorContext actorContext)
    : IQueryHandler<ListGoogleChatSpacesQuery, GoogleChatSpacesPageDto>
{
    public async Task<Result<GoogleChatSpacesPageDto>> HandleAsync(
        ListGoogleChatSpacesQuery query,
        CancellationToken ct)
    {
        var userId = await userRepository.ResolveActorUserIdAsync(actorContext.ActorId, actorContext.SessionId, ct);
        if (!userId.HasValue)
            return Error.Unauthorized("AUTHZ_ACTOR_UNKNOWN", "Authenticated user could not be resolved.");

        return await chatApiClient.ListSpacesAsync(userId.Value, query.PageSize, query.PageToken, ct);
    }
}
