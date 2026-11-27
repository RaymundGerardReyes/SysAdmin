using System.Text.Json;
using EduQuest.Domain.Governance.SafeRestore;
using EduQuest.Domain.Governance.SectionVisibility;
using EduQuest.Domain.Identity.Sessions;
using EduQuest.Domain.Migration.Rehearsals;
using EduQuest.Domain.Notifications.Deliveries;
using EduQuest.Domain.Notifications.Rules;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Outbox;

public sealed class RecordFieldsRestoredNotificationOutboxHandler(EduQuestDbContext dbContext) : IOutboxEventHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    public string EventTypeFullName => typeof(RecordFieldsRestoredDomainEvent).FullName!;

    public async Task HandleAsync(string payloadJson, string correlationId, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<RecordFieldsRestoredDomainEvent>(payloadJson, JsonOptions);
        if (evt is null) return;

        var dedup = NotificationDeduplicationPolicy.ForDomainEvent(
            NotificationTriggerType.RecordFieldsRestored, evt.EntityType, evt.EntityId, evt.EventId);
        if (await dbContext.Notifications.AsNoTracking().AnyAsync(n => n.DeduplicationKey == dedup, ct)) return;

        dbContext.Notifications.Add(Notification.Create(
            dedup,
            "RULE-SAFE-RESTORE",
            NotificationTriggerType.RecordFieldsRestored,
            NotificationSeverity.Warning,
            "GovernanceAdmin",
            $"Safe Restore Applied: {evt.EntityType}",
            $"Actor {evt.RestoredByActorId} restored [{string.Join(", ", evt.RestoredFields)}] on {evt.EntityType}/{evt.EntityId}: {evt.AuditReason}",
            evt.EntityType,
            evt.EntityId,
            "/governance/audit",
            evt.OccurredAtUtc));
        await dbContext.SaveChangesAsync(ct);
    }
}

public sealed class HeadingSectionVisibilityNotificationOutboxHandler(EduQuestDbContext dbContext) : IOutboxEventHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    public string EventTypeFullName => typeof(HeadingSectionVisibilityChangedDomainEvent).FullName!;

    public async Task HandleAsync(string payloadJson, string correlationId, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<HeadingSectionVisibilityChangedDomainEvent>(payloadJson, JsonOptions);
        if (evt is null) return;

        var dedup = NotificationDeduplicationPolicy.ForDomainEvent(
            NotificationTriggerType.HeadingSectionVisibilityChanged,
            nameof(DocumentSectionVisibility),
            evt.SectionVisibilityId.ToString(),
            evt.EventId);
        if (await dbContext.Notifications.AsNoTracking().AnyAsync(n => n.DeduplicationKey == dedup, ct)) return;

        var action = evt.IsHidden ? "Hidden" : "Restored";
        dbContext.Notifications.Add(Notification.Create(
            dedup,
            "RULE-SECTION-VISIBILITY",
            NotificationTriggerType.HeadingSectionVisibilityChanged,
            NotificationSeverity.Info,
            "GovernanceAdmin",
            $"Section {action}: {evt.SectionPath}",
            $"Heading '{evt.HeadingTitle}' in '{evt.DocumentKey}' was {action.ToLowerInvariant()} by {evt.ActorId}.",
            nameof(DocumentSectionVisibility),
            evt.SectionVisibilityId.ToString(),
            "/governance/section-visibility",
            evt.OccurredAtUtc));
        await dbContext.SaveChangesAsync(ct);
    }
}

public sealed class UserSessionsRevokedNotificationOutboxHandler(EduQuestDbContext dbContext) : IOutboxEventHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    public string EventTypeFullName => typeof(UserSessionsRevokedDomainEvent).FullName!;

    public async Task HandleAsync(string payloadJson, string correlationId, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<UserSessionsRevokedDomainEvent>(payloadJson, JsonOptions);
        if (evt is null) return;

        var dedup = NotificationDeduplicationPolicy.ForDomainEvent(
            NotificationTriggerType.UserSessionsRevoked, "ApplicationUser", evt.UserId.ToString(), evt.EventId);
        if (await dbContext.Notifications.AsNoTracking().AnyAsync(n => n.DeduplicationKey == dedup, ct)) return;

        dbContext.Notifications.Add(Notification.Create(
            dedup,
            "RULE-SESSIONS-REVOKED",
            NotificationTriggerType.UserSessionsRevoked,
            NotificationSeverity.High,
            "SecurityAdmin",
            $"Sessions Revoked: {evt.UserBusinessId}",
            $"{evt.RevokedSessionCount} active session(s) revoked by {evt.RevokedByActorId}: {evt.Reason}",
            "ApplicationUser",
            evt.UserId.ToString(),
            "/identity/users",
            evt.OccurredAtUtc));
        await dbContext.SaveChangesAsync(ct);
    }
}

public sealed class MigrationRehearsalCompletedNotificationOutboxHandler(EduQuestDbContext dbContext) : IOutboxEventHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    public string EventTypeFullName => typeof(MigrationRehearsalCompletedDomainEvent).FullName!;

    public async Task HandleAsync(string payloadJson, string correlationId, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<MigrationRehearsalCompletedDomainEvent>(payloadJson, JsonOptions);
        if (evt is null) return;

        var dedup = NotificationDeduplicationPolicy.ForDomainEvent(
            NotificationTriggerType.MigrationRehearsalCompleted, "MigrationRun", evt.MigrationRunId.ToString(), evt.EventId);
        if (await dbContext.Notifications.AsNoTracking().AnyAsync(n => n.DeduplicationKey == dedup, ct)) return;

        var severity = evt.Status == ReconciliationStatus.Passed
            ? NotificationSeverity.Info
            : NotificationSeverity.High;

        dbContext.Notifications.Add(Notification.Create(
            dedup,
            "RULE-MIGRATION-REHEARSAL",
            NotificationTriggerType.MigrationRehearsalCompleted,
            severity,
            "GovernanceAdmin",
            $"Migration Rehearsal {evt.Status}",
            $"Run {evt.MigrationRunId}: Source={evt.SourceRowCount}, Staged={evt.StagedValidCount}, Quarantined={evt.QuarantinedExceptionCount}.",
            "MigrationRun",
            evt.MigrationRunId.ToString(),
            $"/migration/rehearsals/{evt.MigrationRunId}",
            evt.OccurredAtUtc));
        await dbContext.SaveChangesAsync(ct);
    }
}
