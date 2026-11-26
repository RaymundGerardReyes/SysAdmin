using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Governance.Audit;
using EduQuest.Domain.Governance.SafeRestore;
using EduQuest.Infrastructure.Persistence.Context;
using EduQuest.Infrastructure.Persistence.Interceptors;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EduQuest.Infrastructure.Persistence.Governance;

public sealed class PostgresAuditTrailWriter(
    EduQuestDbContext dbContext,
    NpgsqlDataSource dataSource,
    ChangeSetAuditCollector auditCollector)
    : IAuditTrailWriter
{
    public async Task StageSuccessAuditAsync(CommandAuditContext context, CancellationToken ct)
    {
        var mutations = auditCollector.Drain();

        var auditEvent = AuditEvent.Create(
            commandName: context.CommandName,
            actionType: InferActionType(context.CommandName, mutations),
            actorType: ParseActorType(context.ActorType),
            actorId: context.ActorId,
            resultStatus: AuditResultStatus.Succeeded,
            correlationId: context.CorrelationId,
            idempotencyKey: context.IdempotencyKey,
            clientIpAddress: context.ClientIpAddress,
            targetEntityType: context.TargetEntityType ?? mutations.FirstOrDefault()?.EntityType,
            targetEntityId: context.TargetEntityId ?? mutations.FirstOrDefault()?.EntityId,
            auditReason: context.AuditReason,
            errorCode: null,
            errorMessage: null,
            occurredAtUtc: context.OccurredAtUtc);

        foreach (var mutation in mutations)
        {
            foreach (var diff in mutation.FieldDiffs)
            {
                auditEvent.AddChange(
                    mutation.EntityType,
                    mutation.EntityId,
                    diff.FieldName,
                    diff.OldValueJson,
                    diff.NewValueJson);
            }
        }

        await dbContext.AuditEvents.AddAsync(auditEvent, ct);

        // Append monotonic RecordVersion snapshots for every mutated entity inside the same transaction
        foreach (var group in mutations.GroupBy(m => (m.EntityType, m.EntityId)))
        {
            var latestMutation = group.Last();
            var currentMaxVersion = await dbContext.RecordVersions
                .AsNoTracking()
                .Where(v => v.EntityType == latestMutation.EntityType && v.EntityId == latestMutation.EntityId)
                .Select(v => (int?)v.VersionNumber)
                .MaxAsync(ct) ?? 0;

            var snapshot = RecordVersion.Create(
                entityType: latestMutation.EntityType,
                entityId: latestMutation.EntityId,
                versionNumber: currentMaxVersion + 1,
                entityRowVersion: latestMutation.PostSaveRowVersion,
                snapshotJson: latestMutation.SnapshotJson,
                sourceAuditEventId: auditEvent.Id,
                capturedByActorId: context.ActorId,
                capturedAtUtc: context.OccurredAtUtc);

            await dbContext.RecordVersions.AddAsync(snapshot, ct);
        }
    }

    public async Task RecordFailureAuditAsync(
        CommandAuditContext context,
        string resultStatus,
        string errorCode,
        string errorMessage,
        CancellationToken ct)
    {
        var statusEnum = string.Equals(resultStatus, "Denied", StringComparison.OrdinalIgnoreCase)
            ? AuditResultStatus.Denied
            : AuditResultStatus.Failed;

        // Scrub out-of-band failure text with the exact same sanitizer used by SecretRedactionAuditInterceptor
        var safeReason = SecretRedactionSanitizer.Scrub(context.AuditReason);
        var safeErrorMessage = SecretRedactionSanitizer.Scrub(errorMessage);
        if (safeErrorMessage is { Length: > 1000 })
        {
            safeErrorMessage = safeErrorMessage[..1000];
        }

        const string sql = """
            INSERT INTO governance.audit_events
                (id, command_name, action_type, actor_type, actor_id, result_status,
                 correlation_id, idempotency_key, client_ip_address,
                 target_entity_type, target_entity_id, audit_reason,
                 error_code, error_message, occurred_at_utc)
            VALUES
                (@id, @cmd, @action, @actorType, @actorId, @status,
                 @corrId, @idemKey, @ip,
                 @entityType, @entityId, @reason,
                 @errCode, @errMsg, @occurredAt);
            """;

        await using var cmd = dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("id", Guid.CreateVersion7());
        cmd.Parameters.AddWithValue("cmd", context.CommandName);
        cmd.Parameters.AddWithValue("action", (int)InferActionType(context.CommandName, []));
        cmd.Parameters.AddWithValue("actorType", (int)ParseActorType(context.ActorType));
        cmd.Parameters.AddWithValue("actorId", context.ActorId);
        cmd.Parameters.AddWithValue("status", (int)statusEnum);
        cmd.Parameters.AddWithValue("corrId", context.CorrelationId);
        cmd.Parameters.AddWithValue("idemKey", context.IdempotencyKey);
        cmd.Parameters.AddWithValue("ip", (object?)context.ClientIpAddress ?? DBNull.Value);
        cmd.Parameters.AddWithValue("entityType", (object?)context.TargetEntityType ?? DBNull.Value);
        cmd.Parameters.AddWithValue("entityId", (object?)context.TargetEntityId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("reason", (object?)safeReason ?? DBNull.Value);
        cmd.Parameters.AddWithValue("errCode", errorCode);
        cmd.Parameters.AddWithValue("errMsg", (object?)safeErrorMessage ?? DBNull.Value);
        cmd.Parameters.AddWithValue("occurredAt", context.OccurredAtUtc);

        await cmd.ExecuteNonQueryAsync(ct);
    }

    private static AuditActionType InferActionType(
        string commandName,
        IReadOnlyList<CapturedEntityMutation> mutations)
    {
        if (commandName.Contains("SafeRestore", StringComparison.OrdinalIgnoreCase))
            return AuditActionType.SafeRestore;
        if (commandName.Contains("Section", StringComparison.OrdinalIgnoreCase))
            return AuditActionType.VisibilityChange;
        if (commandName.StartsWith("Identity.", StringComparison.OrdinalIgnoreCase))
            return AuditActionType.SecurityOperation;
        if (commandName.StartsWith("Migration.", StringComparison.OrdinalIgnoreCase))
            return AuditActionType.MigrationSync;
        if (mutations.Any(m => m.OriginalState == EntityState.Added))
            return AuditActionType.Create;
        if (mutations.Any(m => m.OriginalState == EntityState.Deleted))
            return AuditActionType.Delete;

        return AuditActionType.Update;
    }

    private static AuditActorType ParseActorType(string actorType) => actorType switch
    {
        "ApplicationUser" => AuditActorType.ApplicationUser,
        "SystemWorker" => AuditActorType.SystemWorker,
        "MigrationJob" => AuditActorType.MigrationJob,
        _ => AuditActorType.Anonymous
    };
}
