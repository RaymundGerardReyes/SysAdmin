using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Domain.Common;
using EduQuest.Domain.Migration.Contracts;

namespace EduQuest.Application.Features.Migration.Contracts;

/// <summary>
/// Shared rules for recording a contract check. The baseline always comes from the registered contract,
/// never from whatever headers were observed first, so checking the right tab also repairs an older wrong baseline.
/// </summary>
internal static class ContractCheck
{
    public static Result<SchemaContractReference> Resolve(
        ISchemaContractCatalog catalog,
        string contractKey,
        string sheetTabName)
    {
        var reference = catalog.Find(contractKey);
        if (reference is null)
        {
            return Error.BusinessRule(
                "UNKNOWN_SCHEMA_CONTRACT",
                $"Contract '{contractKey}' is not registered. Choose a registered contract.");
        }

        if (!reference.IsBlockedLegacy && !reference.IsOwnTab(sheetTabName))
        {
            return Error.BusinessRule(
                "SCHEMA_CONTRACT_TAB_MISMATCH",
                $"Contract '{reference.ContractKey}' reads the '{reference.SheetTabName}' tab, not '{sheetTabName.Trim()}'. Nothing was recorded.");
        }

        return reference;
    }

    public static async Task<SchemaContractStatus> RecordAsync(
        IMigrationRepository repository,
        SchemaContractReference reference,
        SchemaFingerprint observed,
        DateTimeOffset utcNow,
        CancellationToken ct)
    {
        var status = reference.IsBlockedLegacy
            ? SchemaContractStatus.DeprecatedBlocked
            : reference.ExpectedFingerprint == observed
                ? SchemaContractStatus.Valid
                : SchemaContractStatus.DriftBlocked;

        var existing = await repository.GetContractSnapshotAsync(reference.ContractKey, ct);
        if (existing is null)
        {
            await repository.AddContractSnapshotAsync(
                ContractRegistrySnapshot.CreateOrEvaluate(
                    reference.ContractKey,
                    reference.SheetTabName,
                    reference.Version,
                    reference.ExpectedFingerprint,
                    observed,
                    status,
                    utcNow),
                ct);
        }
        else
        {
            existing.UpdateEvaluation(
                reference.SheetTabName,
                reference.Version,
                reference.ExpectedFingerprint,
                observed,
                status,
                utcNow);
        }

        return status;
    }
}
