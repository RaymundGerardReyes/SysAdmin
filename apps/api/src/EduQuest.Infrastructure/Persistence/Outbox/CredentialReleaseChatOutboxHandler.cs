using System.Text.Json;
using EduQuest.Application.Abstractions.Notifications;
using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Access.Credentials;
using EduQuest.Domain.Notifications.Deliveries;
using EduQuest.Domain.Notifications.Rules;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EduQuest.Infrastructure.Persistence.Outbox;

/// <summary>
/// Outbox consumer for CredentialReleaseIssuedDomainEvent:
/// 1) Creates the deduplicated in-app notification (never containing passwords).
/// 2) Attempts external Google Chat DM delivery using a stable RequestId across retries.
/// 3) Appends immutable NotificationDelivery attempt records (preserving InApp even when Chat is unavailable or suppressed).
/// </summary>
public sealed class CredentialReleaseChatOutboxHandler(
    EduQuestDbContext dbContext,
    IGoogleChatNotificationClient googleChatClient,
    TimeProvider timeProvider,
    ILogger<CredentialReleaseChatOutboxHandler> logger)
    : IOutboxEventHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public string EventTypeFullName => typeof(CredentialReleaseIssuedDomainEvent).FullName!;

    public async Task HandleAsync(string payloadJson, string correlationId, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<CredentialReleaseIssuedDomainEvent>(payloadJson, JsonOptions);
        if (evt is null) return;

        var row = await (
            from r in dbContext.CredentialReleases.AsNoTracking()
            join a in dbContext.AccessAssignments.AsNoTracking() on r.AccessAssignmentId equals a.Id
            join sa in dbContext.ServiceAccounts.AsNoTracking() on r.ServiceAccountId equals sa.Id
            join svc in dbContext.Services.AsNoTracking() on sa.ServiceId equals svc.Id
            join emp in dbContext.Employees.AsNoTracking() on r.RecipientEmployeeId equals emp.Id
            where r.Id == evt.CredentialReleaseId
            select new
            {
                Release = r,
                Assignment = a,
                Account = sa,
                ServiceName = svc.Name,
                Employee = emp
            }
        ).FirstOrDefaultAsync(ct);

        if (row is null) return;

        var utcNow = timeProvider.GetUtcNow();
        var portalPath = $"/access/credential-releases/{evt.CredentialReleaseId}";
        var dedup = NotificationDeduplicationPolicy.ForDomainEvent(
            NotificationTriggerType.CredentialReleaseIssued,
            nameof(CredentialRelease),
            evt.CredentialReleaseId.ToString(),
            evt.EventId);

        var notification = await dbContext.Notifications
            .Include(n => n.Deliveries)
            .FirstOrDefaultAsync(n => n.DeduplicationKey == dedup, ct);

        if (notification is null)
        {
            notification = Notification.Create(
                dedup,
                ruleCode: "RULE-CREDENTIAL-RELEASE",
                NotificationTriggerType.CredentialReleaseIssued,
                NotificationSeverity.Info,
                recipientScope: "*",
                title: $"Protected Credential Ready: {row.ServiceName}",
                message: $"One-time credential release issued for {row.Employee.Name.DerivedFullName} ({row.Account.AccountIdentifier.Value}). Retrieve in EduQuest before {evt.ExpiresAtUtc:yyyy-MM-dd HH:mm} UTC.",
                subjectEntityType: nameof(CredentialRelease),
                subjectEntityId: evt.CredentialReleaseId.ToString(),
                actionRoute: portalPath,
                utcNow: evt.OccurredAtUtc);

            dbContext.Notifications.Add(notification);
            await dbContext.SaveChangesAsync(ct);
        }

        // Idempotency guard: if Google Chat already delivered for this notification, never send again.
        var existingChatAttempts = notification.Deliveries
            .Where(d => string.Equals(d.Channel, NotificationDelivery.GoogleChatChannel, StringComparison.Ordinal))
            .OrderBy(d => d.AttemptNumber)
            .ToList();

        if (existingChatAttempts.Any(d => d.Status == DeliveryChannelStatus.Delivered))
        {
            return;
        }

        // Reuse the same stable RequestId across every retry/DLQ replay for Google Chat requestId idempotency.
        var stableRequestId = existingChatAttempts
            .Select(d => d.ExternalRequestId)
            .FirstOrDefault(id => id.HasValue && id.Value != Guid.Empty)
            ?? evt.CredentialReleaseId;

        var nextAttempt = existingChatAttempts.Count + 1;

        var chatIdentity = await dbContext.EmployeeChatIdentities
            .FirstOrDefaultAsync(x => x.EmployeeId == evt.RecipientEmployeeId, ct);

        if (chatIdentity is null)
        {
            notification.RecordDeliveryAttempt(NotificationDelivery.CreateSuppressedExternal(
                notification.Id,
                NotificationDelivery.GoogleChatChannel,
                nextAttempt,
                stableRequestId,
                errorCode: "CHAT_IDENTITY_NOT_MAPPED",
                errorMessage: "No verified Google Chat user resource mapping exists for this employee. In-app notification remains available.",
                externalSpaceName: null,
                utcNow: utcNow));
            await dbContext.SaveChangesAsync(ct);
            return;
        }

        var sendResult = await googleChatClient.SendCredentialReleaseNoticeAsync(
            new GoogleChatCredentialNoticeRequest(
                RequestId: stableRequestId,
                RecipientChatUserResourceName: chatIdentity.GoogleChatUserResourceName,
                KnownDirectMessageSpaceName: chatIdentity.DirectMessageSpaceName,
                RecipientDisplayName: row.Employee.Name.DerivedFullName,
                ServiceName: row.ServiceName,
                AccountIdentifier: row.Account.AccountIdentifier.Value,
                AccessRole: row.Assignment.AccessRole,
                ExpiresAtUtc: evt.ExpiresAtUtc,
                PortalReleasePath: portalPath,
                ClientAssignedMessageId: $"client-eq-{evt.CredentialReleaseId:N}"),
            ct);

        if (sendResult.Outcome == GoogleChatDeliveryOutcome.Delivered)
        {
            if (!string.IsNullOrWhiteSpace(sendResult.SpaceName) &&
                !string.Equals(chatIdentity.DirectMessageSpaceName, sendResult.SpaceName, StringComparison.Ordinal))
            {
                chatIdentity.CacheDirectMessageSpace(sendResult.SpaceName, utcNow);
            }

            notification.RecordDeliveryAttempt(NotificationDelivery.CreateDeliveredExternal(
                notification.Id,
                NotificationDelivery.GoogleChatChannel,
                nextAttempt,
                stableRequestId,
                externalMessageId: sendResult.MessageResourceName ?? $"spaces/delivered/{stableRequestId:N}",
                externalSpaceName: sendResult.SpaceName,
                utcNow: utcNow));
            await dbContext.SaveChangesAsync(ct);
            return;
        }

        if (!sendResult.IsRetryable)
        {
            notification.RecordDeliveryAttempt(NotificationDelivery.CreateSuppressedExternal(
                notification.Id,
                NotificationDelivery.GoogleChatChannel,
                nextAttempt,
                stableRequestId,
                errorCode: sendResult.ErrorCode ?? "GOOGLE_CHAT_SUPPRESSED",
                errorMessage: sendResult.SafeErrorMessage ?? "Google Chat delivery suppressed; in-app notification preserved.",
                externalSpaceName: sendResult.SpaceName,
                utcNow: utcNow));
            await dbContext.SaveChangesAsync(ct);
            logger.LogWarning(
                "Google Chat delivery suppressed for CredentialRelease {ReleaseId}: {ErrorCode} (CorrelationId={CorrelationId})",
                evt.CredentialReleaseId,
                sendResult.ErrorCode,
                correlationId);
            return;
        }

        notification.RecordDeliveryAttempt(NotificationDelivery.CreateFailedExternal(
            notification.Id,
            NotificationDelivery.GoogleChatChannel,
            nextAttempt,
            stableRequestId,
            errorCode: sendResult.ErrorCode ?? "GOOGLE_CHAT_TRANSIENT_FAILURE",
            errorMessage: sendResult.SafeErrorMessage ?? "Transient Google Chat API error.",
            externalSpaceName: sendResult.SpaceName,
            utcNow: utcNow));
        await dbContext.SaveChangesAsync(ct);

        throw new InvalidOperationException(
            $"Google Chat transient delivery failure ({sendResult.ErrorCode}): {sendResult.SafeErrorMessage}");
    }
}

public sealed class ServiceAccountCredentialRotatedOutboxHandler(EduQuestDbContext dbContext) : IOutboxEventHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public string EventTypeFullName => typeof(ServiceAccountCredentialRefRotatedDomainEvent).FullName!;

    public async Task HandleAsync(string payloadJson, string correlationId, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<ServiceAccountCredentialRefRotatedDomainEvent>(payloadJson, JsonOptions);
        if (evt is null) return;

        await OutboxNotificationDispatcher.DispatchAsync(
            dbContext,
            NotificationTriggerType.ServiceAccountCredentialRotated,
            "RULE-SA-VAULT-ROTATED",
            NotificationSeverity.Warning,
            "*",
            nameof(ServiceAccount),
            evt.ServiceAccountId.ToString(),
            evt.EventId,
            $"Service Account Vault Reference Updated: {evt.AccountIdentifier}",
            $"Vault reference for '{evt.AccountIdentifier}' was updated by {evt.RotatedByActorId}. Pending releases referencing the prior pointer were invalidated; re-issue credential releases for affected staff if the underlying vault secret rotated.",
            $"/access/services/{evt.ServiceId}/accounts",
            evt.OccurredAtUtc,
            ct);
    }
}
