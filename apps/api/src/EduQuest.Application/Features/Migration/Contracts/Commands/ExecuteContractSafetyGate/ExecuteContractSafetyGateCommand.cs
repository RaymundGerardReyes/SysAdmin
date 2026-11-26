using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Migration.Contracts;
using FluentValidation;

namespace EduQuest.Application.Features.Migration.Contracts.Commands.ExecuteContractSafetyGate;

public sealed record ExecuteContractSafetyGateCommand(
    string ContractKey,
    string SheetTabName,
    IReadOnlyList<string> ObservedHeaders,
    string IdempotencyKey)
    : IControlledCommand<ContractSafetyGateResultDto>
{
    public string CommandName => "Migration.ExecuteContractSafetyGate";
    public string? TargetEntityType => nameof(ContractRegistrySnapshot);
    public string? TargetEntityId => ContractKey;
}

public sealed record ContractSafetyGateResultDto(
    string ContractKey,
    string SheetTabName,
    string ObservedFingerprint,
    string ExpectedFingerprint,
    string Status,
    string SafetyVerdict,
    string Message);

public sealed class ExecuteContractSafetyGateValidator : AbstractValidator<ExecuteContractSafetyGateCommand>
{
    public ExecuteContractSafetyGateValidator()
    {
        RuleFor(x => x.ContractKey).NotEmpty().MaximumLength(80);
        RuleFor(x => x.SheetTabName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.ObservedHeaders).NotNull();
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed record ListContractStatusesQuery : IQuery<IReadOnlyList<ContractRegistryStatusDto>>
{
    public string QueryName => "Migration.ListContractStatuses";
    public string? TargetEntityType => nameof(ContractRegistrySnapshot);
}
