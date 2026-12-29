using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Migration.Contracts.Commands.RunWorkbookInventory;

public sealed class RunWorkbookInventoryHandler(
    IMigrationRepository migrationRepository,
    ISchemaContractCatalog contractCatalog,
    TimeProvider timeProvider)
    : IControlledCommandHandler<RunWorkbookInventoryCommand, WorkbookInventoryReportDto>
{
    public async Task<Result<WorkbookInventoryReportDto>> HandleAsync(
        RunWorkbookInventoryCommand command,
        CancellationToken ct)
    {
        // Resolve every tab before recording any, so one wrong tab leaves the registry untouched.
        var checks = new List<(WorkbookTabInventoryInput Tab, SchemaContractReference Reference)>(command.Tabs.Count);
        foreach (var tab in command.Tabs)
        {
            var resolved = ContractCheck.Resolve(contractCatalog, tab.ContractKey, tab.TabName);
            if (resolved.IsFailure)
            {
                return resolved.Error;
            }

            checks.Add((tab, resolved.Value));
        }

        var utcNow = timeProvider.GetUtcNow();
        var results = new List<WorkbookTabInventoryResultDto>(checks.Count);

        foreach (var (tab, reference) in checks)
        {
            var fp = contractCatalog.ComputeFingerprint(tab.Headers);
            var status = await ContractCheck.RecordAsync(migrationRepository, reference, fp, utcNow, ct);

            results.Add(new WorkbookTabInventoryResultDto(
                tab.TabName,
                reference.ContractKey,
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
