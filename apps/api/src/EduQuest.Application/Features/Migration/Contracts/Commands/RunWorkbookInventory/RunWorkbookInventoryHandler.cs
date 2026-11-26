using System.Security.Cryptography;
using System.Text;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using EduQuest.Domain.Migration.Contracts;

namespace EduQuest.Application.Features.Migration.Contracts.Commands.RunWorkbookInventory;

public sealed class RunWorkbookInventoryHandler(
    IMigrationRepository migrationRepository,
    TimeProvider timeProvider)
    : IControlledCommandHandler<RunWorkbookInventoryCommand, WorkbookInventoryReportDto>
{
    public async Task<Result<WorkbookInventoryReportDto>> HandleAsync(
        RunWorkbookInventoryCommand command,
        CancellationToken ct)
    {
        var utcNow = timeProvider.GetUtcNow();
        var results = new List<WorkbookTabInventoryResultDto>(command.Tabs.Count);

        foreach (var tab in command.Tabs)
        {
            var canonical = string.Join('|', tab.Headers.Select(h => h.Trim().ToLowerInvariant()));
            var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)))[..32];
            var fp = SchemaFingerprint.Create(hash);

            var status = string.Equals(tab.ContractKey, "ThirdPartyLegacyV1", StringComparison.OrdinalIgnoreCase)
                ? SchemaContractStatus.DeprecatedBlocked
                : SchemaContractStatus.Valid;

            var existing = await migrationRepository.GetContractSnapshotAsync(tab.ContractKey, ct);
            if (existing is null)
            {
                await migrationRepository.AddContractSnapshotAsync(
                    ContractRegistrySnapshot.CreateOrEvaluate(tab.ContractKey, tab.TabName, "v1", fp, fp, status, utcNow),
                    ct);
            }
            else
            {
                var matchStatus = status == SchemaContractStatus.DeprecatedBlocked
                    ? SchemaContractStatus.DeprecatedBlocked
                    : (existing.ExpectedFingerprint == fp ? SchemaContractStatus.Valid : SchemaContractStatus.DriftBlocked);
                existing.UpdateEvaluation(fp, matchStatus, utcNow);
                status = matchStatus;
            }

            results.Add(new WorkbookTabInventoryResultDto(
                tab.TabName,
                tab.ContractKey,
                fp.Value,
                tab.NonEmptyRowCount,
                status.ToString()));
        }

        return new WorkbookInventoryReportDto(
            command.WorkbookId,
            results.Count,
            results.Sum(t => t.NonEmptyRowCount),
            utcNow,
            results);
    }
}
