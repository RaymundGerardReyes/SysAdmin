namespace EduQuest.Infrastructure.GoogleSheets.Adapters;

public sealed record CanonicalThirdPartyAccessSheetRow(
    int RowNumber,
    string ServiceBusinessId,
    string ServiceName,
    string Category,
    string AccountIdentifier,
    bool IsSharedAccount,
    string EmployeeBusinessId,
    string AccessRole);

public static class ThirdPartyCompactV2SheetAdapter
{
    public static IReadOnlyList<CanonicalThirdPartyAccessSheetRow> ParseRows(IReadOnlyList<IReadOnlyList<string>> rows) =>
        rows.Select((r, idx) => new CanonicalThirdPartyAccessSheetRow(
            idx + 2,
            At(r, 0),
            At(r, 1),
            At(r, 2),
            At(r, 3),
            string.Equals(At(r, 4), "TRUE", StringComparison.OrdinalIgnoreCase),
            At(r, 5),
            At(r, 6))).ToArray();

    private static string At(IReadOnlyList<string> row, int i) => i < row.Count ? row[i].Trim() : string.Empty;
}
