using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Domain.Migration.Contracts;

namespace EduQuest.Infrastructure.GoogleSheets.Contracts;

public sealed class SchemaContractDetector(IMigrationRepository migrationRepository) : ISchemaContractDetector
{
    public async Task<SchemaContractGateResult> EvaluateAsync(
        string contractKey,
        string? sourceSpreadsheetId,
        CancellationToken ct)
    {
        _ = sourceSpreadsheetId;

        if (string.Equals(contractKey, "ThirdPartyLegacyV1", StringComparison.OrdinalIgnoreCase))
        {
            return new SchemaContractGateResult(
                SchemaContractGateStatus.LegacyBlocked,
                "THIRD_PARTY_LEGACY_V1_BLOCKED",
                "Legacy unnormalized ThirdPartyLegacyV1 sheet contract is permanently blocked. Upgrade source sheet to ThirdPartyCompactV2.");
        }

        if (!SchemaContractRegistry.Definitions.TryGetValue(contractKey, out var def))
        {
            return new SchemaContractGateResult(
                SchemaContractGateStatus.DriftDetected,
                "UNKNOWN_SCHEMA_CONTRACT",
                $"Contract key '{contractKey}' is not registered in SchemaContractRegistry.");
        }

        if (def.IsBlockedLegacy)
        {
            return new SchemaContractGateResult(
                SchemaContractGateStatus.LegacyBlocked,
                "LEGACY_CONTRACT_BLOCKED",
                $"Contract '{contractKey}' is deprecated and blocked.");
        }

        var snapshot = await migrationRepository.GetContractSnapshotAsync(contractKey, ct);
        if (snapshot is not null && snapshot.Status == SchemaContractStatus.DriftBlocked)
        {
            return new SchemaContractGateResult(
                SchemaContractGateStatus.DriftDetected,
                "SCHEMA_HEADER_DRIFT_DETECTED",
                $"Contract '{contractKey}' on tab '{snapshot.SheetTabName}' failed header fingerprint parity.");
        }

        var unresolvedBlocking = await migrationRepository.CountUnresolvedBlockingExceptionsAsync(null, ct);
        if (unresolvedBlocking > 0)
        {
            return new SchemaContractGateResult(
                SchemaContractGateStatus.QualityGateFailed,
                "UNRESOLVED_BLOCKING_QUALITY_EXCEPTIONS",
                $"Migration blocked by {unresolvedBlocking} unresolved blocking data quality exception(s).");
        }

        return new SchemaContractGateResult(SchemaContractGateStatus.Valid);
    }
}
