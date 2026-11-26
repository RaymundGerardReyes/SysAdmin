using EduQuest.Application.Abstractions.Sheets;

namespace EduQuest.Infrastructure.GoogleSheets;

/// <summary>
/// Strictly read-only Google Sheets gateway (Phases 0-6 invariant: zero write methods exist on this gateway).
/// </summary>
public sealed class ReadOnlySheetGateway : IReadOnlySheetGateway
{
    public Task<IReadOnlyList<RawSheetTabPayload>> ReadWorkbookTabsAsync(
        string spreadsheetId,
        IReadOnlyCollection<string>? tabFilter,
        CancellationToken ct)
    {
        _ = spreadsheetId;
        _ = tabFilter;
        _ = ct;
        return Task.FromResult<IReadOnlyList<RawSheetTabPayload>>([]);
    }
}
