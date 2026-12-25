using EduQuest.Domain.Common;

namespace EduQuest.Domain.Governance.SafeRestore;

public sealed class RecordVersion : EntityBase<Guid>
{
    private RecordVersion(
        Guid id,
        string entityType,
        string entityId,
        int versionNumber,
        long entityRowVersion,
        string snapshotJson,
        Guid sourceAuditEventId,
        string capturedByActorId,
        DateTimeOffset capturedAtUtc)
        : base(id)
    {
        EntityType = entityType;
        EntityId = entityId;
        VersionNumber = versionNumber;
        EntityRowVersion = entityRowVersion;
        SnapshotJson = snapshotJson;
        SourceAuditEventId = sourceAuditEventId;
        CapturedByActorId = capturedByActorId;
        CapturedAtUtc = capturedAtUtc;
    }

    private RecordVersion()
    {
        EntityType = string.Empty;
        EntityId = string.Empty;
        SnapshotJson = "{}";
        CapturedByActorId = string.Empty;
    }

    public string EntityType { get; private set; }
    public string EntityId { get; private set; }
    public int VersionNumber { get; private set; }
    public long EntityRowVersion { get; private set; }
    public string SnapshotJson { get; private set; }
    public Guid SourceAuditEventId { get; private set; }
    public string CapturedByActorId { get; private set; }
    public DateTimeOffset CapturedAtUtc { get; private set; }

    public static RecordVersion Create(
        string entityType,
        string entityId,
        int versionNumber,
        long entityRowVersion,
        string snapshotJson,
        Guid sourceAuditEventId,
        string capturedByActorId,
        DateTimeOffset capturedAtUtc)
    {
        if (versionNumber <= 0)
        {
            throw new DomainException("RECORD_VERSION_INVALID", "Version number must be positive.");
        }

        return new RecordVersion(
            Guid.CreateVersion7(),
            entityType.Trim(),
            entityId.Trim(),
            versionNumber,
            entityRowVersion,
            snapshotJson,
            sourceAuditEventId,
            capturedByActorId,
            capturedAtUtc);
    }
}
