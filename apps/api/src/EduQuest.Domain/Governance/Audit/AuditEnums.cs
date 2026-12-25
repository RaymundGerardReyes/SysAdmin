namespace EduQuest.Domain.Governance.Audit;

public enum AuditActionType
{
    Create = 1,
    Update = 2,
    Delete = 3,
    StateTransition = 4,
    SafeRestore = 5,
    VisibilityChange = 6,
    SecurityOperation = 7,
    MigrationSync = 8
}

public enum AuditActorType
{
    Anonymous = 0,
    ApplicationUser = 1,
    SystemWorker = 2,
    MigrationJob = 3
}

public enum AuditResultStatus
{
    Succeeded = 1,
    Denied = 2,
    Failed = 3
}
