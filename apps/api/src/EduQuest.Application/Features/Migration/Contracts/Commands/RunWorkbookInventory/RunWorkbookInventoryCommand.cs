using EduQuest.Application.Abstractions.Messaging;
using FluentValidation;

namespace EduQuest.Application.Features.Migration.Contracts.Commands.RunWorkbookInventory;

public sealed record WorkbookTabInventoryInput(
    string TabName,
    string ContractKey,
    IReadOnlyList<string> Headers,
    int NonEmptyRowCount);

public sealed record RunWorkbookInventoryCommand(
    string WorkbookId,
    IReadOnlyList<WorkbookTabInventoryInput> Tabs,
    string IdempotencyKey)
    : IControlledCommand<WorkbookInventoryReportDto>
{
    public string CommandName => "Migration.RunWorkbookInventory";
    public string? TargetEntityType => "WorkbookInventory";
    public string? TargetEntityId => WorkbookId;
}

public sealed record WorkbookTabInventoryResultDto(
    string TabName,
    string ContractKey,
    string HeaderFingerprint,
    int NonEmptyRowCount,
    string Status);

public sealed record WorkbookInventoryReportDto(
    string WorkbookId,
    int TotalTabs,
    int TotalRows,
    DateTimeOffset InspectedAtUtc,
    IReadOnlyList<WorkbookTabInventoryResultDto> Tabs);

public sealed class RunWorkbookInventoryValidator : AbstractValidator<RunWorkbookInventoryCommand>
{
    public RunWorkbookInventoryValidator()
    {
        RuleFor(x => x.WorkbookId).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Tabs).NotEmpty();
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}
