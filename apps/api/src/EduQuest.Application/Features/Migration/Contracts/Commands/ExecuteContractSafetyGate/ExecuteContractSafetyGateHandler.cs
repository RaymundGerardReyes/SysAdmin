using System.Security.Cryptography;
using System.Text;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Domain.Common;
using EduQuest.Domain.Migration.Contracts;

namespace EduQuest.Application.Features.Migration.Contracts.Commands.ExecuteContractSafetyGate;

public sealed class ExecuteContractSafetyGateHandler(
    IMigrationRepository migrationRepository,
    ISchemaContractDetector contractDetector,
    TimeProvider timeProvider)
    : IControlledCommandHandler<ExecuteContractSafetyGateCommand, ContractSafetyGateResultDto>
{
    public async Task<Result<ContractSafetyGateResultDto>> HandleAsync(
        ExecuteContractSafetyGateCommand command,
        CancellationToken ct)
    {
        var canonicalHeaders = string.Join('|', command.ObservedHeaders.Select(h => h.Trim().ToLowerInvariant()));
        var observedHash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(canonicalHeaders)))[..32];
        var observedFp = SchemaFingerprint.Create(observedHash);

        var gate = await contractDetector.EvaluateAsync(command.ContractKey, null, ct);
        if (gate.Status == SchemaContractGateStatus.LegacyBlocked)
        {
            return Error.BusinessRule(
                gate.FailureCode ?? "THIRD_PARTY_LEGACY_V1_BLOCKED",
                gate.FailureMessage ?? "Legacy ThirdPartyLegacyV1 sheet format is permanently blocked.");
        }

        var existing = await migrationRepository.GetContractSnapshotAsync(command.ContractKey, ct);
        var expectedFp = existing?.ExpectedFingerprint ?? observedFp;
        var status = string.Equals(expectedFp.Value, observedFp.Value, StringComparison.Ordinal)
            ? SchemaContractStatus.Valid
            : SchemaContractStatus.DriftBlocked;

        var utcNow = timeProvider.GetUtcNow();
        if (existing is null)
        {
            var created = ContractRegistrySnapshot.CreateOrEvaluate(
                command.ContractKey,
                command.SheetTabName,
                "v1",
                expectedFp,
                observedFp,
                status,
                utcNow);
            await migrationRepository.AddContractSnapshotAsync(created, ct);
        }
        else
        {
            existing.UpdateEvaluation(observedFp, status, utcNow);
        }

        var verdict = status == SchemaContractStatus.Valid ? "ALLOW" : "BLOCK";
        return new ContractSafetyGateResultDto(
            command.ContractKey,
            command.SheetTabName,
            observedFp.Value,
            expectedFp.Value,
            status.ToString(),
            verdict,
            verdict == "ALLOW"
                ? $"Contract '{command.ContractKey}' verified with fingerprint {observedFp.Value}."
                : $"Header drift detected on '{command.SheetTabName}': expected {expectedFp.Value}, observed {observedFp.Value}.");
    }
}

public sealed class ListContractStatusesHandler(IMigrationRepository migrationRepository)
    : IQueryHandler<ListContractStatusesQuery, IReadOnlyList<ContractRegistryStatusDto>>
{
    public async Task<Result<IReadOnlyList<ContractRegistryStatusDto>>> HandleAsync(
        ListContractStatusesQuery query,
        CancellationToken ct) =>
        Result<IReadOnlyList<ContractRegistryStatusDto>>.Success(
            await migrationRepository.ListContractStatusesAsync(ct));
}
