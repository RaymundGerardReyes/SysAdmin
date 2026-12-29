using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Domain.Common;
using EduQuest.Domain.Migration.Contracts;

namespace EduQuest.Application.Features.Migration.Contracts.Commands.ExecuteContractSafetyGate;

public sealed class ExecuteContractSafetyGateHandler(
    IMigrationRepository migrationRepository,
    ISchemaContractDetector contractDetector,
    ISchemaContractCatalog contractCatalog,
    TimeProvider timeProvider)
    : IControlledCommandHandler<ExecuteContractSafetyGateCommand, ContractSafetyGateResultDto>
{
    public async Task<Result<ContractSafetyGateResultDto>> HandleAsync(
        ExecuteContractSafetyGateCommand command,
        CancellationToken ct)
    {
        var gate = await contractDetector.EvaluateAsync(command.ContractKey, null, ct);
        if (gate.Status == SchemaContractGateStatus.LegacyBlocked)
        {
            return Error.BusinessRule(
                gate.FailureCode ?? "THIRD_PARTY_LEGACY_V1_BLOCKED",
                gate.FailureMessage ?? "Legacy ThirdPartyLegacyV1 sheet format is permanently blocked.");
        }

        var resolved = ContractCheck.Resolve(contractCatalog, command.ContractKey, command.SheetTabName);
        if (resolved.IsFailure)
        {
            return resolved.Error;
        }

        var reference = resolved.Value;
        var expectedFp = reference.ExpectedFingerprint;
        var observedFp = contractCatalog.ComputeFingerprint(command.ObservedHeaders);
        var status = await ContractCheck.RecordAsync(
            migrationRepository, reference, observedFp, timeProvider.GetUtcNow(), ct);

        var verdict = status == SchemaContractStatus.Valid ? "ALLOW" : "BLOCK";
        return new ContractSafetyGateResultDto(
            reference.ContractKey,
            reference.SheetTabName,
            observedFp.Value,
            expectedFp.Value,
            status.ToString(),
            verdict,
            verdict == "ALLOW"
                ? $"Contract '{reference.ContractKey}' verified with fingerprint {observedFp.Value}."
                : $"Headers on '{reference.SheetTabName}' do not match. Expected, in order: {string.Join(", ", reference.ExpectedHeaders)}.");
    }
}

public sealed class ListContractStatusesHandler(
    IMigrationRepository migrationRepository,
    ISchemaContractCatalog contractCatalog)
    : IQueryHandler<ListContractStatusesQuery, IReadOnlyList<ContractRegistryStatusDto>>
{
    public async Task<Result<IReadOnlyList<ContractRegistryStatusDto>>> HandleAsync(
        ListContractStatusesQuery query,
        CancellationToken ct)
    {
        var stored = await migrationRepository.ListContractStatusesAsync(ct);
        return Result<IReadOnlyList<ContractRegistryStatusDto>>.Success(stored.Select(WithTrustedStatus).ToArray());
    }

    /// <summary>A verdict reached against another tab or baseline is reported as unverified until the contract is checked again.</summary>
    private ContractRegistryStatusDto WithTrustedStatus(ContractRegistryStatusDto row) =>
        contractCatalog.Find(row.ContractKey) is { IsBlockedLegacy: false } reference
        && !reference.Matches(row.SheetTabName, row.ExpectedFingerprint)
            ? row with { Status = nameof(SchemaContractStatus.Unverified) }
            : row;
}
