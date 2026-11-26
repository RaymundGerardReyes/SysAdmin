namespace EduQuest.Domain.Migration.Rehearsals;

public enum ReconciliationStatus
{
    Pending = 0,
    InProgress = 1,
    Passed = 2,
    FailedParityMismatch = 3,
    BlockedByQualityGates = 4
}
