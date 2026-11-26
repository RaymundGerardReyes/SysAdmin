namespace EduQuest.Domain.Migration.Rehearsals;

public sealed record EntityMappingProvenance(
    string SourceSheetName,
    string ContractVersion,
    string TargetBoundedContext,
    string TargetEntityType);
