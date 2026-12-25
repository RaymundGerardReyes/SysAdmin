using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Sheets;
using FluentValidation;

namespace EduQuest.Application.Features.Migration.Sync.Commands.SyncLoginRegistrySheet;

public sealed record SyncLoginRegistrySheetCommand(
    string Mode,
    string? SpreadsheetId,
    IReadOnlyList<LoginRegistrySheetEntry>? InlineEntries,
    string IdempotencyKey)
    : IControlledCommand<LoginRegistrySyncResultDto>
{
    public string CommandName => "Migration.SyncLoginRegistrySheet";
    public string? TargetEntityType => "LoginRegistrySync";
}

public sealed class SyncLoginRegistrySheetValidator : AbstractValidator<SyncLoginRegistrySheetCommand>
{
    public SyncLoginRegistrySheetValidator()
    {
        RuleFor(x => x.Mode).NotEmpty().MaximumLength(32);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}
