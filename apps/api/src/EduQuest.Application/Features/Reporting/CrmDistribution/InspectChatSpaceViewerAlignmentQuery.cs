using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Reporting.CrmDistribution;

public sealed record InspectChatSpaceViewerAlignmentQuery(
    string SpaceId,
    IReadOnlyList<string> AllowlistedEmails)
    : IQuery<CrmSpaceViewerAlignmentDto>
{
    public string QueryName => "Reporting.ForwardCrmReportToChat";
    public string TargetEntityType => "GoogleChatSpace";
    public string TargetEntityId => SpaceId;
}

public sealed class InspectChatSpaceViewerAlignmentValidator : AbstractValidator<InspectChatSpaceViewerAlignmentQuery>
{
    public InspectChatSpaceViewerAlignmentValidator()
    {
        RuleFor(x => x.SpaceId).NotEmpty().MaximumLength(160);
    }
}

public sealed class InspectChatSpaceViewerAlignmentHandler(
    ICrmDistributionRepository repository,
    ICrmChatDistributionGateway gateway,
    ICurrentActorContext actorContext)
    : IQueryHandler<InspectChatSpaceViewerAlignmentQuery, CrmSpaceViewerAlignmentDto>
{
    public async Task<Result<CrmSpaceViewerAlignmentDto>> HandleAsync(
        InspectChatSpaceViewerAlignmentQuery query,
        CancellationToken ct)
    {
        var user = await repository.ResolveCurrentUserAsync(actorContext.ActorId, actorContext.SessionId, ct);
        if (user is null)
            return Error.Unauthorized("CRM_ACTOR_UNRESOLVED", "Could not resolve authenticated user.");

        return await gateway.InspectSpaceViewerAlignmentAsync(
            user.Value.UserId, query.SpaceId, query.AllowlistedEmails ?? [], ct);
    }
}
