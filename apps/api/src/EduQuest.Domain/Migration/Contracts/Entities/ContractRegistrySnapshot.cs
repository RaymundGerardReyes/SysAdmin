using EduQuest.Domain.Common;

namespace EduQuest.Domain.Migration.Contracts;

public sealed class ContractRegistrySnapshot : AuditableEntity<Guid>
{
    private ContractRegistrySnapshot(
        Guid id,
        string contractKey,
        string sheetTabName,
        string contractVersion,
        SchemaFingerprint expectedFingerprint,
        SchemaFingerprint? observedFingerprint,
        SchemaContractStatus status,
        DateTimeOffset evaluatedAtUtc)
        : base(id)
    {
        ContractKey = contractKey;
        SheetTabName = sheetTabName;
        ContractVersion = contractVersion;
        ExpectedFingerprint = expectedFingerprint;
        ObservedFingerprint = observedFingerprint;
        Status = status;
        EvaluatedAtUtc = evaluatedAtUtc;
    }

    private ContractRegistrySnapshot()
    {
        ContractKey = string.Empty;
        SheetTabName = string.Empty;
        ContractVersion = string.Empty;
        ExpectedFingerprint = default!;
    }

    public string ContractKey { get; private set; }
    public string SheetTabName { get; private set; }
    public string ContractVersion { get; private set; }
    public SchemaFingerprint ExpectedFingerprint { get; private set; }
    public SchemaFingerprint? ObservedFingerprint { get; private set; }
    public SchemaContractStatus Status { get; private set; }
    public DateTimeOffset EvaluatedAtUtc { get; private set; }

    public static ContractRegistrySnapshot CreateOrEvaluate(
        string contractKey,
        string sheetTabName,
        string contractVersion,
        SchemaFingerprint expectedFingerprint,
        SchemaFingerprint? observedFingerprint,
        SchemaContractStatus status,
        DateTimeOffset utcNow) =>
        new(
            Guid.CreateVersion7(),
            contractKey.Trim(),
            sheetTabName.Trim(),
            contractVersion.Trim(),
            expectedFingerprint,
            observedFingerprint,
            status,
            utcNow);

    /// <summary>Records a new check and realigns the baseline with the registered contract.</summary>
    public void UpdateEvaluation(
        string sheetTabName,
        string contractVersion,
        SchemaFingerprint expectedFingerprint,
        SchemaFingerprint? observedFingerprint,
        SchemaContractStatus status,
        DateTimeOffset utcNow)
    {
        SheetTabName = sheetTabName.Trim();
        ContractVersion = contractVersion.Trim();
        ExpectedFingerprint = expectedFingerprint;
        ObservedFingerprint = observedFingerprint;
        Status = status;
        EvaluatedAtUtc = utcNow;
    }
}
