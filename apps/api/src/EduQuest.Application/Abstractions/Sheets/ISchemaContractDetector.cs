namespace EduQuest.Application.Abstractions.Sheets;

public enum SchemaContractGateStatus
{
    Valid = 1,
    DriftDetected = 2,
    LegacyBlocked = 3,
    QualityGateFailed = 4
}

public sealed record SchemaContractGateResult(
    SchemaContractGateStatus Status,
    string? FailureCode = null,
    string? FailureMessage = null)
{
    public bool IsPassed => Status == SchemaContractGateStatus.Valid;
}

public interface ISchemaContractDetector
{
    Task<SchemaContractGateResult> EvaluateAsync(
        string contractKey,
        string? sourceSpreadsheetId,
        CancellationToken ct);
}
