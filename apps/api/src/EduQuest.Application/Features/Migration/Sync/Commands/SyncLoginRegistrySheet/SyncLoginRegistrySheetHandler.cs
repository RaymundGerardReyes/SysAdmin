using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Migration.Sync.Commands.SyncLoginRegistrySheet;

public sealed class SyncLoginRegistrySheetHandler(ILoginRegistrySyncService syncService)
    : IControlledCommandHandler<SyncLoginRegistrySheetCommand, LoginRegistrySyncResultDto>
{
    public async Task<Result<LoginRegistrySyncResultDto>> HandleAsync(
        SyncLoginRegistrySheetCommand command,
        CancellationToken ct) =>
        Result<LoginRegistrySyncResultDto>.Success(
            await syncService.SynchronizeAsync(command.Mode, command.SpreadsheetId, command.InlineEntries, ct));
}
