namespace EduQuest.Application.Abstractions.Sheets;

public sealed record RawSheetTabPayload(
    string TabName,
    IReadOnlyList<string> Headers,
    IReadOnlyList<IReadOnlyList<string>> Rows);

public interface IReadOnlySheetGateway
{
    Task<IReadOnlyList<RawSheetTabPayload>> ReadWorkbookTabsAsync(
        string spreadsheetId,
        IReadOnlyCollection<string>? tabFilter,
        CancellationToken ct);
}
