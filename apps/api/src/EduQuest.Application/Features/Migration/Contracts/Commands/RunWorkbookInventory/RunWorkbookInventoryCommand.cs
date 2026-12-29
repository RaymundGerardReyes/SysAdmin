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
        RuleForEach(x => x.Tabs).ChildRules(tab =>
        {
            tab.RuleFor(t => t.TabName).NotEmpty().MaximumLength(120);
            tab.RuleFor(t => t.ContractKey).NotEmpty().MaximumLength(80);
            tab.RuleFor(t => t.Headers).NotNull();
            tab.RuleFor(t => t.NonEmptyRowCount).GreaterThanOrEqualTo(0);
        });
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}
