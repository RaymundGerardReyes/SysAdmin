using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Reporting.CrmDistribution;

public sealed record GetSharedCrmReportByIdQuery(Guid DeliveryId)
    : IQuery<CrmSharedReportDetailDto>
{
    public string QueryName => "Reporting.ViewSharedCrmReport";
    public string TargetEntityType => "CrmReportDelivery";
    public string TargetEntityId => DeliveryId.ToString();
}

public sealed class GetSharedCrmReportByIdHandler(
    ICrmDistributionRepository repository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IQueryHandler<GetSharedCrmReportByIdQuery, CrmSharedReportDetailDto>
{
    public async Task<Result<CrmSharedReportDetailDto>> HandleAsync(
        GetSharedCrmReportByIdQuery query,
        CancellationToken ct)
    {
        var user = await repository.ResolveCurrentUserAsync(actorContext.ActorId, actorContext.SessionId, ct);
        if (user is null)
            return Error.Unauthorized("CRM_VIEWER_UNAUTHENTICATED", "Sign in with your EduQuest account to view this report.");

        var delivery = await repository.GetDeliveryByIdAsync(query.DeliveryId, ct);
        if (delivery is null)
            return Error.NotFound("CRM_SHARE_NOT_FOUND", "Shared CRM report delivery was not found.");

        if (!delivery.IsViewerAuthorized(user.Value.NormalizedEmail, user.Value.IsSuperAdmin))
        {
            return Error.Forbidden(
                "CRM_SHARE_VIEWER_NOT_AUTHORIZED",
                $"Access to '{delivery.Title}' is restricted to authorized viewer emails. Signed-in account '{user.Value.NormalizedEmail}' is not on the allowlist.");
        }

        var utcNow = timeProvider.GetUtcNow();
        var grant = delivery.ViewerGrants.FirstOrDefault(g =>
            string.Equals(g.NormalizedEmail, user.Value.NormalizedEmail, StringComparison.OrdinalIgnoreCase));
        if (grant is not null)
        {
            grant.RecordView(utcNow);
            await repository.SaveChangesAsync(ct);
        }

        var isExpired = delivery.ExpiresAtUtc <= utcNow || delivery.PayloadPrunedAtUtc.HasValue;
        var grants = delivery.ViewerGrants
            .Select(g => new CrmViewerGrantDto(
                g.Id, g.NormalizedEmail, g.DmSpaceName, g.DeliveryStatus,
                g.FirstViewedAtUtc, g.LastDownloadedAtUtc, g.DownloadCount))
            .ToArray();

        return new CrmSharedReportDetailDto(
            delivery.Id,
            delivery.DeliveryBusinessId,
            delivery.Title,
            delivery.PurposeSummary,
            delivery.WindowLabel,
            delivery.SenderDisplayName,
            delivery.SenderEmail,
            delivery.ReportKind.ToString(),
            CrmDistributionDtoMapper.DeserializeList(delivery.IncludedActorsJson),
            delivery.ReportSummaryJson,
            delivery.PrimaryFileName,
            CrmDistributionDtoMapper.ExtractAvailableFormats(delivery),
            delivery.ExpiresAtUtc,
            delivery.CreatedAtUtc,
            isExpired,
            grants);
    }
}
