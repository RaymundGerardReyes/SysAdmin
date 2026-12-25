using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Access.Credentials;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Access.Credentials.Queries;

public sealed record GetCredentialReleaseStatusQuery(Guid ReleaseId)
    : IQuery<CredentialReleaseStatusDto>
{
    public string QueryName => "Access.GetCredentialReleaseStatus";
    public string? TargetEntityType => nameof(CredentialRelease);
    public string? TargetEntityId => ReleaseId.ToString();
}

public sealed class GetCredentialReleaseStatusHandler(
    ICredentialReleaseRepository releaseRepository,
    IApplicationUserRepository userRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IQueryHandler<GetCredentialReleaseStatusQuery, CredentialReleaseStatusDto>
{
    public async Task<Result<CredentialReleaseStatusDto>> HandleAsync(
        GetCredentialReleaseStatusQuery query,
        CancellationToken ct)
    {
        var actorUserId = await userRepository.ResolveActorUserIdAsync(actorContext.ActorId, actorContext.SessionId, ct);
        if (!actorUserId.HasValue)
        {
            return Error.Unauthorized("AUTHZ_ACTOR_UNKNOWN", "Authenticated actor could not be resolved.");
        }

        var user = await userRepository.GetByIdAsync(actorUserId.Value, ct);
        if (user is null)
        {
            return Error.Unauthorized("AUTHZ_ACTOR_UNKNOWN", "Authenticated actor could not be resolved.");
        }

        var dto = await releaseRepository.GetStatusByIdAsync(
            query.ReleaseId,
            user.LinkedEmployeeId,
            timeProvider.GetUtcNow(),
            ct);

        if (dto is null)
        {
            return Error.NotFound("CREDENTIAL_RELEASE_NOT_FOUND", "Credential release was not found.");
        }

        var isRecipient = user.LinkedEmployeeId.HasValue && user.LinkedEmployeeId.Value == dto.RecipientEmployeeId;
        if (!isRecipient)
        {
            var canInspectAny = await releaseRepository.UserHasPermissionAsync(
                user.Id,
                "Access.ListAssignmentCredentialReleases",
                ct);
            if (!canInspectAny)
            {
                return Error.Forbidden(
                    "CREDENTIAL_RELEASE_FORBIDDEN",
                    "You are not authorized to inspect this credential release.");
            }
        }

        return dto;
    }
}

public sealed record ListAssignmentCredentialReleasesQuery(Guid AssignmentId)
    : IQuery<IReadOnlyList<CredentialReleaseStatusDto>>
{
    public string QueryName => "Access.ListAssignmentCredentialReleases";
    public string? TargetEntityType => nameof(CredentialRelease);
    public string? TargetEntityId => AssignmentId.ToString();
}

public sealed class ListAssignmentCredentialReleasesHandler(
    ICredentialReleaseRepository releaseRepository,
    IApplicationUserRepository userRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IQueryHandler<ListAssignmentCredentialReleasesQuery, IReadOnlyList<CredentialReleaseStatusDto>>
{
    public async Task<Result<IReadOnlyList<CredentialReleaseStatusDto>>> HandleAsync(
        ListAssignmentCredentialReleasesQuery query,
        CancellationToken ct)
    {
        var actorUserId = await userRepository.ResolveActorUserIdAsync(actorContext.ActorId, actorContext.SessionId, ct);
        Guid? linkedEmployeeId = null;
        if (actorUserId.HasValue)
        {
            var user = await userRepository.GetByIdAsync(actorUserId.Value, ct);
            linkedEmployeeId = user?.LinkedEmployeeId;
        }

        var items = await releaseRepository.ListByAssignmentAsync(
            query.AssignmentId,
            linkedEmployeeId,
            timeProvider.GetUtcNow(),
            ct);

        return Result<IReadOnlyList<CredentialReleaseStatusDto>>.Success(items);
    }
}
