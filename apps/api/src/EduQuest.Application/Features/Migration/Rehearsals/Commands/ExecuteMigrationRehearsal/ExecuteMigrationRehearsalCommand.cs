using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Migration.Rehearsals;
using FluentValidation;

namespace EduQuest.Application.Features.Migration.Rehearsals.Commands.ExecuteMigrationRehearsal;

public sealed record ProvenanceInputDto(
    string SourceSheetName,
    int SourceRowNumber,
    string SourceRowHash,
    string TargetEntityType,
    string TargetBusinessId);

public sealed record ExecuteMigrationRehearsalCommand(
    string WorkbookId,
    string ContractKey,
    string ManifestHash,
    bool IsDryRun,
    int SourceRowCount,
    int StagedValidCount,
    int QuarantinedExceptionCount,
    int SkippedEmptyCount,
    IReadOnlyList<ProvenanceInputDto>? ProvenanceSample,
    string IdempotencyKey)
    : IControlledCommand<MigrationReconciliationScorecardDto>, ISchemaContractGuardedCommand
{
    public string CommandName => "Migration.ExecuteMigrationRehearsal";
    public string? TargetEntityType => nameof(MigrationRun);
    public string? SourceSpreadsheetId => WorkbookId;
}

public sealed class ExecuteMigrationRehearsalValidator : AbstractValidator<ExecuteMigrationRehearsalCommand>
{
    public ExecuteMigrationRehearsalValidator()
    {
        RuleFor(x => x.WorkbookId).NotEmpty().MaximumLength(128);
        RuleFor(x => x.ContractKey).NotEmpty().MaximumLength(80);
        RuleFor(x => x.ManifestHash).NotEmpty().MaximumLength(128);
        RuleFor(x => x.SourceRowCount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.StagedValidCount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.QuarantinedExceptionCount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.SkippedEmptyCount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}
