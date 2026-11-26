using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Identity.Sessions.Queries;

public sealed record GetCurrentSessionQuery() : IQuery<CurrentSessionDetails>
{
    public string QueryName => "Identity.GetCurrentSession";
}

public sealed class GetCurrentSessionHandler(
    IApplicationUserRepository userRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IQueryHandler<GetCurrentSessionQuery, CurrentSessionDetails>
{
    public async Task<Result<CurrentSessionDetails>> HandleAsync(
        GetCurrentSessionQuery query,
        CancellationToken ct)
    {
        if (!actorContext.IsAuthenticated || actorContext.SessionId is null)
        {
            return Error.Unauthorized("SESSION_MISSING", "No active application session context is present.");
        }

        var details = await userRepository.GetActiveSessionDetailsAsync(
            actorContext.SessionId.Value,
            timeProvider.GetUtcNow(),
            ct);

        return details is not null
            ? Result<CurrentSessionDetails>.Success(details)
            : Error.Unauthorized("SESSION_NOT_FOUND_OR_REVOKED", "The current session is no longer active.");
    }
}
