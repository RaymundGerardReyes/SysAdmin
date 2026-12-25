using System.Text.Json;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Reporting.CrmDistribution;

public sealed record DownloadSharedCrmReportFileQuery(Guid DeliveryId, string? Format = null)
    : IQuery<ReportFileDto>
{
    public string QueryName => "Reporting.ViewSharedCrmReport";
    public string TargetEntityType => "CrmReportDelivery";
    public string TargetEntityId => DeliveryId.ToString();
}

public sealed class DownloadSharedCrmReportFileHandler(
    ICrmDistributionRepository repository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IQueryHandler<DownloadSharedCrmReportFileQuery, ReportFileDto>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<Result<ReportFileDto>> HandleAsync(
        DownloadSharedCrmReportFileQuery query,
        CancellationToken ct)
    {
        var user = await repository.ResolveCurrentUserAsync(actorContext.ActorId, actorContext.SessionId, ct);
        if (user is null)
            return Error.Unauthorized("CRM_VIEWER_UNAUTHENTICATED", "Sign in to download this shared CRM report.");

        var delivery = await repository.GetDeliveryByIdAsync(query.DeliveryId, ct);
        if (delivery is null)
            return Error.NotFound("CRM_SHARE_NOT_FOUND", "Shared CRM report delivery was not found.");

        if (!delivery.IsViewerAuthorized(user.Value.NormalizedEmail, user.Value.IsSuperAdmin))
        {
            return Error.Forbidden(
                "CRM_SHARE_VIEWER_NOT_AUTHORIZED",
                $"Signed-in account '{user.Value.NormalizedEmail}' is not authorized to download this report.");
        }

        var utcNow = timeProvider.GetUtcNow();
        if (delivery.ExpiresAtUtc <= utcNow || delivery.PayloadPrunedAtUtc.HasValue || delivery.PrimaryFileBytes is null)
            return Error.PreconditionFailed("CRM_SHARE_EXPIRED", "This shared CRM report snapshot has expired and its file payload has been pruned.");

        var requestedFmt = (query.Format ?? string.Empty).Trim().ToLowerInvariant();
        var primaryExt = Path.GetExtension(delivery.PrimaryFileName).TrimStart('.').ToLowerInvariant();

        ReportFileDto file;
        if (string.IsNullOrWhiteSpace(requestedFmt) || string.Equals(requestedFmt, primaryExt, StringComparison.OrdinalIgnoreCase))
        {
            file = new ReportFileDto(delivery.PrimaryFileName, delivery.PrimaryContentType, delivery.PrimaryFileBytes, 0);
        }
        else
        {
            var extras = string.IsNullOrWhiteSpace(delivery.AdditionalArtifactsJson)
                ? []
                : JsonSerializer.Deserialize<List<CrmStoredArtifactEntry>>(delivery.AdditionalArtifactsJson, JsonOptions) ?? [];
            var match = extras.FirstOrDefault(e => string.Equals(e.Format, requestedFmt, StringComparison.OrdinalIgnoreCase));
            if (match is null)
                return Error.NotFound("CRM_SHARE_FORMAT_NOT_FOUND", $"Format '{requestedFmt}' was not included in this shared delivery.");

            file = new ReportFileDto(match.FileName, match.ContentType, Convert.FromBase64String(match.ContentBase64), 0);
        }

        var grant = delivery.ViewerGrants.FirstOrDefault(g =>
            string.Equals(g.NormalizedEmail, user.Value.NormalizedEmail, StringComparison.OrdinalIgnoreCase));
        if (grant is not null)
        {
            grant.RecordDownload(utcNow);
            await repository.SaveChangesAsync(ct);
        }

        return file;
    }
}
