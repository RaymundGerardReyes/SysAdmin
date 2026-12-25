using EduQuest.Domain.Governance.Audit;
using EduQuest.Domain.Governance.SafeRestore;
using EduQuest.Domain.Governance.SectionVisibility;

namespace EduQuest.Application.Abstractions.Persistence;

public sealed record AuditEventSearchFilter(
    string? CommandName,
    string? ActorId,
    string? TargetEntityType,
    string? TargetEntityId,
    AuditResultStatus? ResultStatus,
    DateTimeOffset? FromUtc,
    DateTimeOffset? ToUtc,
    string? Cursor,
    int Limit = 25);

public sealed record AuditChangeDto(
    string EntityType,
    string EntityId,
    string FieldName,
    string? OldValueJson,
    string? NewValueJson);

public sealed record AuditEventSummaryDto(
    Guid Id,
    string CommandName,
    string ActionType,
    string ActorType,
    string ActorId,
    string ResultStatus,
    string CorrelationId,
    string? ClientIpAddress,
    string? TargetEntityType,
    string? TargetEntityId,
    string? AuditReason,
    string? ErrorCode,
    DateTimeOffset OccurredAtUtc,
    IReadOnlyList<AuditChangeDto> Changes);

public sealed record AuditEventDetailDto(
    Guid Id,
    string CommandName,
    string ActionType,
    string ActorType,
    string ActorId,
    string ResultStatus,
    string CorrelationId,
    string IdempotencyKey,
    string? ClientIpAddress,
    string? TargetEntityType,
    string? TargetEntityId,
    string? AuditReason,
    string? ErrorCode,
    string? ErrorMessage,
    DateTimeOffset OccurredAtUtc,
    IReadOnlyList<AuditChangeDto> Changes);

public interface IAuditRepository
{
    Task<CursorPage<AuditEventSummaryDto>> SearchAsync(AuditEventSearchFilter filter, CancellationToken ct);
    Task<AuditEventDetailDto?> GetByIdWithChangesAsync(Guid auditEventId, CancellationToken ct);
    Task<int> CountSuccessfulCommandEventsAsync(string commandName, string targetEntityId, CancellationToken ct);
}

public interface IRecordVersionRepository
{
    Task<RecordVersion?> GetByIdAsync(Guid versionId, CancellationToken ct);
    Task<RecordVersion?> GetLatestAsync(string entityType, string entityId, CancellationToken ct);
    Task<IReadOnlyList<RecordVersion>> ListByEntityAsync(string entityType, string entityId, int limit, CancellationToken ct);
}

public sealed record LiveRecordSnapshot(
    string EntityType,
    string EntityId,
    long CurrentRowVersion,
    string SnapshotJson);

/// <summary>
/// Pluggable entity-level adapter allowing SafeRestore to inspect live snapshots and apply
/// whitelisted field restorations through each aggregate's domain methods (zero reflection mutation).
/// </summary>
public interface ISafeRestoreTargetApplier
{
    string EntityType { get; }
    Task<LiveRecordSnapshot?> GetLiveSnapshotAsync(string entityId, CancellationToken ct);
    Task<bool> ApplyRestoredFieldsAsync(
        string entityId,
        long expectedRowVersion,
        IReadOnlyDictionary<string, string?> fieldValuesJson,
        CancellationToken ct);
}

public interface ISectionVisibilityRepository
{
    Task<IReadOnlyList<DocumentSectionVisibility>> GetByDocumentKeyAsync(string documentKey, CancellationToken ct);
    Task<IReadOnlyList<DocumentSectionVisibility>> ListHiddenAsync(string? documentKey, CancellationToken ct);
    Task AddRangeAsync(IEnumerable<DocumentSectionVisibility> sections, CancellationToken ct);
}
