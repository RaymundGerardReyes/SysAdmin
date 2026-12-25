using System.Text.Json;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Application.Abstractions.Notifications;
using EduQuest.Domain.Access.Credentials;
using EduQuest.Domain.Notifications.Deliveries;
using EduQuest.Domain.Notifications.Rules;
using EduQuest.Infrastructure.GoogleChat;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.Persistence.Outbox;

/// <summary>
/// Outbox consumer for CredentialReleaseIssuedDomainEvent:
/// 1) Creates the deduplicated in-app notification (never containing passwords).
/// 2) Attempts Google Chat DM delivery via Workspace Bot (when enabled) or the issuing admin's connected Personal Google Chat OAuth.
/// 3) Auto-caches discovered EmployeeChatIdentity mappings and appends immutable NotificationDelivery attempt records.
/// </summary>
public sealed class CredentialReleaseChatOutboxHandler(
    EduQuestDbContext dbContext,
    IGoogleChatNotificationClient googleChatClient,
    IGoogleChatUserCredentialNoticeSender userCredentialNoticeSender,
    IOptions<GoogleChatOptions> googleChatOptions,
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
            select new { Release = r, Assignment = a, Account = sa, ServiceName = svc.Name, Employee = emp }
        ).FirstOrDefaultAsync(ct);

        if (row is null) return;

        var utcNow = timeProvider.GetUtcNow();
        var portalPath = $"/access/credential-releases/{evt.CredentialReleaseId}";
        var dedup = NotificationDeduplicationPolicy.ForDomainEvent(
            NotificationTriggerType.CredentialReleaseIssued, nameof(CredentialRelease), evt.CredentialReleaseId.ToString(), evt.EventId);

        var notification = await dbContext.Notifications
            .Include(n => n.Deliveries)
            .FirstOrDefaultAsync(n => n.DeduplicationKey == dedup, ct);

        if (notification is null)
        {
            notification = Notification.Create(
                dedup, "RULE-CREDENTIAL-RELEASE", NotificationTriggerType.CredentialReleaseIssued, NotificationSeverity.Info,
                "*", $"Protected Credential Ready: {row.ServiceName}",
                $"One-time credential release issued for {row.Employee.Name.DerivedFullName} ({row.Account.AccountIdentifier.Value}). Retrieve in EduQuest before {evt.ExpiresAtUtc:yyyy-MM-dd HH:mm} UTC.",
                nameof(CredentialRelease), evt.CredentialReleaseId.ToString(), portalPath, evt.OccurredAtUtc);

            dbContext.Notifications.Add(notification);
            await dbContext.SaveChangesAsync(ct);
        }

        var existingChatAttempts = notification.Deliveries
            .Where(d => string.Equals(d.Channel, NotificationDelivery.GoogleChatChannel, StringComparison.Ordinal))
            .OrderBy(d => d.AttemptNumber)
            .ToList();

        if (existingChatAttempts.Any(d => d.Status == DeliveryChannelStatus.Delivered)) return;

        var stableRequestId = existingChatAttempts
            .Select(d => d.ExternalRequestId)
            .FirstOrDefault(id => id.HasValue && id.Value != Guid.Empty) ?? evt.CredentialReleaseId;

        var nextAttempt = existingChatAttempts.Count + 1;
        var chatIdentity = await ResolveOrAutoPopulateChatIdentityAsync(
            evt.RecipientEmployeeId, row.Employee.WorkEmail.Value, utcNow, ct);

        var clientMsgId = $"client-eq-{evt.CredentialReleaseId:N}";
        GoogleChatSendResult? sendResult = null;
        string? discoveredUserResource = null;

        if (googleChatOptions.Value.Enabled && chatIdentity is not null)
        {
            sendResult = await googleChatClient.SendCredentialReleaseNoticeAsync(
                new GoogleChatCredentialNoticeRequest(
                    stableRequestId, chatIdentity.GoogleChatUserResourceName, chatIdentity.DirectMessageSpaceName,
                    row.Employee.Name.DerivedFullName, row.ServiceName, row.Account.AccountIdentifier.Value,
                    row.Assignment.AccessRole, evt.ExpiresAtUtc, portalPath, clientMsgId),
                ct);
        }

        if (sendResult is null || sendResult.Outcome == GoogleChatDeliveryOutcome.NotConfigured)
        {
            var issuerUserId = await ResolveIssuerUserIdAsync(evt.IssuedByActorId, ct);
            if (issuerUserId.HasValue)
            {
                var userSend = await userCredentialNoticeSender.SendCredentialReleaseNoticeAsUserAsync(
                    new GoogleChatUserCredentialNoticeRequest(
                        issuerUserId.Value, stableRequestId, row.Employee.WorkEmail.Value,
                        chatIdentity?.GoogleChatUserResourceName, chatIdentity?.DirectMessageSpaceName,
                        row.Employee.Name.DerivedFullName, row.ServiceName, row.Account.AccountIdentifier.Value,
                        row.Assignment.AccessRole, evt.ExpiresAtUtc, portalPath, clientMsgId),
                    ct);
                sendResult = userSend.Delivery;
                discoveredUserResource = userSend.DiscoveredUserResourceName;
            }
            else if (sendResult is null)
            {
                sendResult = new GoogleChatSendResult(
                    GoogleChatDeliveryOutcome.NotConfigured, false, chatIdentity?.DirectMessageSpaceName, null,
                    "GOOGLE_CHAT_SENDER_NOT_CONNECTED",
                    "Neither the Workspace Chat Bot nor the issuing admin's Personal Google Chat Inbox is connected.");
            }
        }

        if (sendResult.Outcome == GoogleChatDeliveryOutcome.Delivered)
        {
            CacheChatIdentityIfPossible(evt.RecipientEmployeeId, chatIdentity, discoveredUserResource, sendResult.SpaceName, utcNow);
            notification.RecordDeliveryAttempt(NotificationDelivery.CreateDeliveredExternal(
                notification.Id, NotificationDelivery.GoogleChatChannel, nextAttempt, stableRequestId,
                sendResult.MessageResourceName ?? $"spaces/delivered/{stableRequestId:N}", sendResult.SpaceName, utcNow));
            await dbContext.SaveChangesAsync(ct);
            return;
        }

        if (!sendResult.IsRetryable)
        {
            notification.RecordDeliveryAttempt(NotificationDelivery.CreateSuppressedExternal(
                notification.Id, NotificationDelivery.GoogleChatChannel, nextAttempt, stableRequestId,
                sendResult.ErrorCode ?? "GOOGLE_CHAT_SUPPRESSED",
                sendResult.SafeErrorMessage ?? "Google Chat delivery suppressed; in-app notification preserved.",
                sendResult.SpaceName, utcNow));
            await dbContext.SaveChangesAsync(ct);
            logger.LogWarning(
                "Google Chat delivery suppressed for CredentialRelease {ReleaseId}: {ErrorCode} - {Message} (CorrelationId={CorrelationId})",
                evt.CredentialReleaseId, sendResult.ErrorCode, sendResult.SafeErrorMessage, correlationId);
            return;
        }

        notification.RecordDeliveryAttempt(NotificationDelivery.CreateFailedExternal(
            notification.Id, NotificationDelivery.GoogleChatChannel, nextAttempt, stableRequestId,
            sendResult.ErrorCode ?? "GOOGLE_CHAT_TRANSIENT_FAILURE",
            sendResult.SafeErrorMessage ?? "Transient Google Chat API error.", sendResult.SpaceName, utcNow));
        await dbContext.SaveChangesAsync(ct);

        throw new InvalidOperationException(
            $"Google Chat transient delivery failure ({sendResult.ErrorCode}): {sendResult.SafeErrorMessage}");
    }

    private async Task<EmployeeChatIdentity?> ResolveOrAutoPopulateChatIdentityAsync(
        Guid employeeId, string workEmail, DateTimeOffset utcNow, CancellationToken ct)
    {
        var existing = await dbContext.EmployeeChatIdentities.FirstOrDefaultAsync(x => x.EmployeeId == employeeId, ct);
        if (existing is not null) return existing;

        var normalizedEmail = workEmail.Trim().ToLowerInvariant();
        var userId = await dbContext.ApplicationUsers.AsNoTracking()
            .Where(u => u.LinkedEmployeeId == employeeId || u.NormalizedEmail == normalizedEmail)
            .Select(u => (Guid?)u.Id)
            .FirstOrDefaultAsync(ct);
        if (!userId.HasValue) return null;

        var subject = await dbContext.GoogleChatConnections.AsNoTracking()
            .Where(c => c.ApplicationUserId == userId.Value)
            .Select(c => c.GoogleSubject)
            .FirstOrDefaultAsync(ct)
            ?? await dbContext.ExternalIdentities.AsNoTracking()
                .Where(e => e.ApplicationUserId == userId.Value)
                .Select(e => e.SubjectId.Value)
                .FirstOrDefaultAsync(ct);

        var candidate = string.IsNullOrWhiteSpace(subject) ? null : $"users/{subject.Trim()}";
        if (!EmployeeChatIdentity.IsValidUserResourceName(candidate)) return null;

        var created = EmployeeChatIdentity.Create(employeeId, candidate!, null, "AutoIdentitySync", utcNow);
        dbContext.EmployeeChatIdentities.Add(created);
        await dbContext.SaveChangesAsync(ct);
        return created;
    }

    private void CacheChatIdentityIfPossible(
        Guid employeeId, EmployeeChatIdentity? existing, string? discoveredUserResource, string? spaceName, DateTimeOffset utcNow)
    {
        if (existing is not null)
        {
            if (EmployeeChatIdentity.IsValidSpaceName(spaceName) &&
                !string.Equals(existing.DirectMessageSpaceName, spaceName, StringComparison.Ordinal))
            {
                existing.CacheDirectMessageSpace(spaceName!, utcNow);
            }
            return;
        }

        if (EmployeeChatIdentity.IsValidUserResourceName(discoveredUserResource))
        {
            var validSpace = EmployeeChatIdentity.IsValidSpaceName(spaceName) ? spaceName!.Trim() : null;
            dbContext.EmployeeChatIdentities.Add(
                EmployeeChatIdentity.Create(employeeId, discoveredUserResource!, validSpace, "UserOAuthDelivery", utcNow));
        }
    }

    private async Task<Guid?> ResolveIssuerUserIdAsync(string issuedByActorId, CancellationToken ct)
    {
        var trimmed = issuedByActorId?.Trim();
        if (string.IsNullOrWhiteSpace(trimmed)) return null;

        if (Guid.TryParse(trimmed, out var parsedId))
        {
            var byId = await dbContext.ApplicationUsers.AsNoTracking()
                .Where(u => u.Id == parsedId)
                .Select(u => (Guid?)u.Id)
                .FirstOrDefaultAsync(ct);
            if (byId.HasValue) return byId;
        }

        var normalized = trimmed.ToLowerInvariant();
        return await dbContext.ApplicationUsers.AsNoTracking()
            .Where(u => u.NormalizedEmail == normalized)
            .Select(u => (Guid?)u.Id)
            .FirstOrDefaultAsync(ct);
    }
}
