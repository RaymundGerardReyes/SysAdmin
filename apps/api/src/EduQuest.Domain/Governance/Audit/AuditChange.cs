using EduQuest.Domain.Common;

namespace EduQuest.Domain.Governance.Audit;

public sealed class AuditChange : EntityBase<Guid>
{
    private AuditChange(
        Guid id,
        Guid auditEventId,
        string entityType,
        string entityId,
        string fieldName,
        string? oldValueJson,
        string? newValueJson)
        : base(id)
    {
        AuditEventId = auditEventId;
        EntityType = entityType;
        EntityId = entityId;
        FieldName = fieldName;
        OldValueJson = oldValueJson;
        NewValueJson = newValueJson;
    }

    private AuditChange()
    {
        EntityType = string.Empty;
        EntityId = string.Empty;
        FieldName = string.Empty;
    }

    public Guid AuditEventId { get; private set; }
    public string EntityType { get; private set; }
    public string EntityId { get; private set; }
    public string FieldName { get; private set; }
    public string? OldValueJson { get; private set; }
    public string? NewValueJson { get; private set; }

    internal static AuditChange Create(
        Guid auditEventId,
        string entityType,
        string entityId,
        string fieldName,
        string? oldValueJson,
        string? newValueJson) =>
        new(Guid.CreateVersion7(), auditEventId, entityType, entityId, fieldName, oldValueJson, newValueJson);
}
