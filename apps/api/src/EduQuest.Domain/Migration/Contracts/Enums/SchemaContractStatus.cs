namespace EduQuest.Domain.Migration.Contracts;

public enum SchemaContractStatus
{
    Valid = 1,
    CompatibleWarning = 2,
    DriftBlocked = 3,
    DeprecatedBlocked = 4,
    Unverified = 5
}
