using EduQuest.Domain.Common;

namespace EduQuest.Domain.Governance.Audit;

public sealed class AuditEvent : EntityBase<Guid>
{
    private readonly List<AuditChange> _changes = [];

    private AuditEvent(
        Guid id,
        string commandName,
        AuditActionType actionType,
        AuditActorType actorType,
        string actorId,
        AuditResultStatus resultStatus,
        string correlationId,
        string idempotencyKey,
        string? clientIpAddress,
        string? targetEntityType,
        string? targetEntityId,
        string? auditReason,
        string? errorCode,
        string? errorMessage,
        DateTimeOffset occurredAtUtc)
        : base(id)
    {
        CommandName = commandName;
        ActionType = actionType;
        ActorType = actorType;
        ActorId = actorId;
        ResultStatus = resultStatus;
        CorrelationId = correlationId;
        IdempotencyKey = idempotencyKey;
        ClientIpAddress = clientIpAddress;
        TargetEntityType = targetEntityType;
        TargetEntityId = targetEntityId;
        AuditReason = auditReason;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
        OccurredAtUtc = occurredAtUtc;
    }

    private AuditEvent()
    {
        CommandName = string.Empty;
        ActorId = string.Empty;
        CorrelationId = string.Empty;
        IdempotencyKey = string.Empty;
    }

    public string CommandName { get; private set; }
    public AuditActionType ActionType { get; private set; }
    public AuditActorType ActorType { get; private set; }
    public string ActorId { get; private set; }
    public AuditResultStatus ResultStatus { get; private set; }
    public string CorrelationId { get; private set; }
    public string IdempotencyKey { get; private set; }
    public string? ClientIpAddress { get; private set; }
    public string? TargetEntityType { get; private set; }
    public string? TargetEntityId { get; private set; }
    public string? AuditReason { get; private set; }
    public string? ErrorCode { get; private set; }
    public string? ErrorMessage { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }

    public IReadOnlyCollection<AuditChange> Changes => _changes.AsReadOnly();

    public static AuditEvent Create(
        string commandName,
        AuditActionType actionType,
        AuditActorType actorType,
        string actorId,
        AuditResultStatus resultStatus,
        string correlationId,
        string idempotencyKey,
        string? clientIpAddress,
        string? targetEntityType,
        string? targetEntityId,
        string? auditReason,
        string? errorCode,
        string? errorMessage,
        DateTimeOffset occurredAtUtc) =>
        new(
            Guid.CreateVersion7(),
            commandName,
            actionType,
            actorType,
            actorId,
            resultStatus,
            correlationId,
            idempotencyKey,
            clientIpAddress,
            targetEntityType,
            targetEntityId,
            auditReason,
            errorCode,
            errorMessage,
            occurredAtUtc);

    public void AddChange(
        string entityType,
        string entityId,
        string fieldName,
        string? oldValueJson,
        string? newValueJson)
    {
        _changes.Add(AuditChange.Create(Id, entityType, entityId, fieldName, oldValueJson, newValueJson));
    }
}
