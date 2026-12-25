using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Domain.Common;
using EduQuest.Domain.Reporting.CrmDistribution;
using EduQuest.Infrastructure.GoogleChat;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.Reporting.CrmIntelligence;

/// <summary>
/// Outbox-safe executor for Google Chat CRM report forwarding across all 3 visibility modes.
/// </summary>
public sealed class CrmChatDistributionService(
    ICrmDistributionRepository repository,
    CrmScheduledAutoSendRunner scheduledRunner,
    GoogleChatUserTokenService tokenService,
    GoogleChatAttachmentUploader attachmentUploader,
    EduQuestDbContext dbContext,
    IOptions<GoogleChatOptions> chatOptions,
    IConfiguration configuration,
    ILogger<CrmChatDistributionService> logger)
    : ICrmChatDistributionGateway
{
    public async Task<Result<CrmSpaceViewerAlignmentDto>> InspectSpaceViewerAlignmentAsync(
        Guid actorUserId,
        string spaceId,
        IReadOnlyCollection<string> allowlistedEmails,
        CancellationToken ct)
    {
        var audit = await attachmentUploader.AuditSpaceMembersAgainstAllowlistAsync(actorUserId, spaceId, allowlistedEmails, ct);
        if (audit.IsFailure) return audit.Error;
        var a = audit.Value;
        return new CrmSpaceViewerAlignmentDto(a.SpaceId, a.TotalHumanMembers, a.MatchedMembers, a.UnlistedMembers);
    }

    public async Task ExecuteScheduledAutoSendAsync(
        Guid scheduleId,
        DateTimeOffset scheduledForUtc,
        string correlationId,
        CancellationToken ct)
    {
        var deliveryId = await scheduledRunner.BuildDeliveryForScheduleAsync(scheduleId, scheduledForUtc, ct);
        if (deliveryId.HasValue)
        {
            await DispatchDeliveryToGoogleChatAsync(deliveryId.Value, correlationId, ct);
        }
    }

    public async Task DispatchDeliveryToGoogleChatAsync(Guid deliveryId, string correlationId, CancellationToken ct)
    {
        var delivery = await repository.GetDeliveryByIdAsync(deliveryId, ct);
        if (delivery is null || delivery.DeliveryStatus == CrmDeliveryStatus.Delivered) return;

        var tokenRes = await tokenService.GetValidAccessTokenAsync(delivery.OwnerApplicationUserId, ct, requireMessageWriteScope: true);
        if (tokenRes.IsFailure)
        {
            delivery.MarkFailed($"{tokenRes.Error.Code}: {tokenRes.Error.Message}");
            await UpdateParentScheduleOutcomeAsync(delivery.ScheduleId, delivery.FailureDetail!, true, ct);
            await repository.SaveChangesAsync(ct);
            return;
        }

        var accessToken = tokenRes.Value.AccessToken;
        var portalBaseUrl = CrmChatDeliveryFormatter.ResolvePortalBaseUrl(chatOptions, configuration);

        if (delivery.VisibilityMode == CrmDeliveryVisibilityMode.RestrictedPortalVaultLink)
        {
            var text = CrmChatDeliveryFormatter.BuildChatMessage(delivery, portalBaseUrl, includeVaultLink: true);
            var send = await attachmentUploader.SendMessageWithAttachmentsAsync(
                accessToken, delivery.TargetSpaceName!, text, [], delivery.Id, ct);
            ApplySingleSendResult(delivery, send);
        }
        else if (delivery.VisibilityMode == CrmDeliveryVisibilityMode.DirectSpaceAttachmentWithMembershipAudit)
        {
            var text = CrmChatDeliveryFormatter.BuildChatMessage(delivery, portalBaseUrl, includeVaultLink: true);
            var uploaded = await UploadDeliveryArtifactsAsync(accessToken, delivery.TargetSpaceName!, delivery, ct);
            if (uploaded.IsFailure)
            {
                delivery.MarkFailed($"{uploaded.Error.Code}: {uploaded.Error.Message}");
            }
            else
            {
                var send = await attachmentUploader.SendMessageWithAttachmentsAsync(
                    accessToken, delivery.TargetSpaceName!, text, uploaded.Value, delivery.Id, ct);
                ApplySingleSendResult(delivery, send);
            }
        }
        else
        {
            await DispatchDirectMessageFanOutAsync(delivery, accessToken, portalBaseUrl, ct);
        }

        await UpdateParentScheduleOutcomeAsync(
            delivery.ScheduleId,
            delivery.DeliveryStatus == CrmDeliveryStatus.Delivered
                ? $"Delivered ({delivery.DeliveryBusinessId})"
                : (delivery.FailureDetail ?? "Failed"),
            false,
            ct);
        await repository.SaveChangesAsync(ct);
        logger.LogInformation(
            "Dispatched CRM delivery {BusinessId} via {Mode} -> {Status} (CorrelationId={CorrelationId}).",
            delivery.DeliveryBusinessId, delivery.VisibilityMode, delivery.DeliveryStatus, correlationId);
    }

    private async Task DispatchDirectMessageFanOutAsync(
        CrmReportDelivery delivery,
        string accessToken,
        string portalBaseUrl,
        CancellationToken ct)
    {
        var knownDmByEmail = await (
            from ci in dbContext.EmployeeChatIdentities.AsNoTracking()
            join e in dbContext.Employees.AsNoTracking() on ci.EmployeeId equals e.Id
            where ci.DirectMessageSpaceName != null
            select new { Email = e.WorkEmail.Value, ci.DirectMessageSpaceName }).ToListAsync(ct);
        var dmLookup = knownDmByEmail.ToDictionary(
            x => x.Email.Trim().ToLowerInvariant(), x => x.DirectMessageSpaceName, StringComparer.OrdinalIgnoreCase);

        int succeeded = 0, failed = 0;
        var errors = new List<string>();
        var text = CrmChatDeliveryFormatter.BuildChatMessage(delivery, portalBaseUrl, includeVaultLink: true);

        foreach (var grant in delivery.ViewerGrants)
        {
            var dmSpace = await attachmentUploader.ResolveOrCreateDirectMessageSpaceAsync(
                accessToken, grant.NormalizedEmail, dmLookup.GetValueOrDefault(grant.NormalizedEmail), ct);
            if (dmSpace.IsFailure)
            {
                grant.RecordDmOutcome(null, null, $"Failed: {dmSpace.Error.Code}");
                errors.Add($"{grant.NormalizedEmail}: {dmSpace.Error.Message}");
                failed++;
                continue;
            }

            var uploaded = await UploadDeliveryArtifactsAsync(accessToken, dmSpace.Value, delivery, ct);
            if (uploaded.IsFailure)
            {
                grant.RecordDmOutcome(dmSpace.Value, null, $"UploadFailed: {uploaded.Error.Code}");
                errors.Add($"{grant.NormalizedEmail}: {uploaded.Error.Message}");
                failed++;
                continue;
            }

            var send = await attachmentUploader.SendMessageWithAttachmentsAsync(
                accessToken, dmSpace.Value, text, uploaded.Value, grant.Id, ct);
            if (send.IsFailure)
            {
                grant.RecordDmOutcome(dmSpace.Value, null, $"SendFailed: {send.Error.Code}");
                errors.Add($"{grant.NormalizedEmail}: {send.Error.Message}");
                failed++;
            }
            else
            {
                grant.RecordDmOutcome(dmSpace.Value, send.Value, "Delivered");
                succeeded++;
            }
        }

        if (succeeded > 0 && failed == 0)
            delivery.MarkDelivered($"DM x{succeeded}", CrmDeliveryStatus.Delivered);
        else if (succeeded > 0)
            delivery.MarkDelivered($"DM x{succeeded} ({failed} failed)", CrmDeliveryStatus.PartiallyDelivered, string.Join(" | ", errors.Take(3)));
        else
            delivery.MarkFailed(string.Join(" | ", errors.Take(3)));
    }

    private async Task<Result<IReadOnlyList<GoogleChatUploadedAttachment>>> UploadDeliveryArtifactsAsync(
        string accessToken,
        string spaceName,
        CrmReportDelivery delivery,
        CancellationToken ct)
    {
        var files = CrmChatDeliveryFormatter.ExtractAllArtifacts(delivery);
        var uploaded = new List<GoogleChatUploadedAttachment>(files.Count);
        foreach (var (name, contentType, bytes) in files)
        {
            var res = await attachmentUploader.UploadAttachmentAsync(accessToken, spaceName, name, contentType, bytes, ct);
            if (res.IsFailure) return res.Error;
            uploaded.Add(res.Value);
        }
        return uploaded;
    }

    private static void ApplySingleSendResult(CrmReportDelivery delivery, Result<string> send)
    {
        if (send.IsSuccess) delivery.MarkDelivered(send.Value, CrmDeliveryStatus.Delivered);
        else delivery.MarkFailed($"{send.Error.Code}: {send.Error.Message}");
    }

    private async Task UpdateParentScheduleOutcomeAsync(Guid? scheduleId, string statusText, bool requiresOAuthReconnect, CancellationToken ct)
    {
        if (!scheduleId.HasValue) return;
        var schedule = await repository.GetScheduleByIdAsync(scheduleId.Value, ct);
        schedule?.RecordExecutionOutcome(statusText, requiresOAuthReconnect);
    }
}
