namespace EduQuest.Application.Abstractions.Persistence;

public sealed record CommandAuditContext(
    string CommandName,
    string IdempotencyKey,
    string? AuditReason,
    string? TargetEntityType,
    string? TargetEntityId,
    string ActorId,
    string ActorType,
    string CorrelationId,
    string? ClientIpAddress,
    DateTimeOffset OccurredAtUtc);

public interface IAuditTrailWriter
{
    /// <summary>
    /// Stages an AuditEvent (+ changed-field AuditChange/RecordVersion snapshots) inside the current
    /// uncommitted UnitOfWork transaction so business state and audit history commit atomically.
    /// </summary>
    Task StageSuccessAuditAsync(CommandAuditContext context, CancellationToken ct);

    /// <summary>
    /// Writes an isolated, append-only AuditEvent outside a rolled-back business transaction so failed
    /// or denied mutation attempts remain traceable without polluting domain state.
    /// </summary>
    Task RecordFailureAuditAsync(
        CommandAuditContext context,
        string resultStatus,
        string errorCode,
        string errorMessage,
        CancellationToken ct);
}
