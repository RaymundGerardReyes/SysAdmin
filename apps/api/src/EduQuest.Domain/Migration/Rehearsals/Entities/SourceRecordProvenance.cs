using EduQuest.Domain.Common;

namespace EduQuest.Domain.Migration.Rehearsals;

public sealed class SourceRecordProvenance : EntityBase<Guid>
{
    private SourceRecordProvenance(
        Guid id,
        Guid migrationRunId,
        string sourceSheetName,
        int sourceRowNumber,
        string sourceRowHash,
        string targetEntityType,
        string targetBusinessId,
        DateTimeOffset capturedAtUtc)
        : base(id)
    {
        MigrationRunId = migrationRunId;
        SourceSheetName = sourceSheetName;
        SourceRowNumber = sourceRowNumber;
        SourceRowHash = sourceRowHash;
        TargetEntityType = targetEntityType;
        TargetBusinessId = targetBusinessId;
        CapturedAtUtc = capturedAtUtc;
    }

    private SourceRecordProvenance()
    {
        SourceSheetName = string.Empty;
        SourceRowHash = string.Empty;
        TargetEntityType = string.Empty;
        TargetBusinessId = string.Empty;
    }

    public Guid MigrationRunId { get; private set; }
    public string SourceSheetName { get; private set; }
    public int SourceRowNumber { get; private set; }
    public string SourceRowHash { get; private set; }
    public string TargetEntityType { get; private set; }
    public string TargetBusinessId { get; private set; }
    public DateTimeOffset CapturedAtUtc { get; private set; }

    public static SourceRecordProvenance Create(
        Guid migrationRunId,
        string sourceSheetName,
        int sourceRowNumber,
        string sourceRowHash,
        string targetEntityType,
        string targetBusinessId,
        DateTimeOffset utcNow) =>
        new(
            Guid.CreateVersion7(),
            migrationRunId,
            sourceSheetName.Trim(),
            sourceRowNumber,
            sourceRowHash.Trim(),
            targetEntityType.Trim(),
            targetBusinessId.Trim(),
            utcNow);
}
