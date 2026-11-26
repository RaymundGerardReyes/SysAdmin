namespace EduQuest.Infrastructure.GoogleSheets.Adapters;

public sealed record CanonicalApplicationUserSheetRow(
    int RowNumber,
    string UserBusinessId,
    string Email,
    string DisplayName,
    string? LinkedEmployeeBusinessId,
    bool DesiredEnabled);

public static class ApplicationUsersV1SheetAdapter
{
    public static IReadOnlyList<CanonicalApplicationUserSheetRow> ParseRows(IReadOnlyList<IReadOnlyList<string>> rows) =>
        rows.Select((r, idx) => new CanonicalApplicationUserSheetRow(
            idx + 2,
            At(r, 0),
            At(r, 1),
            At(r, 2),
            string.IsNullOrWhiteSpace(At(r, 3)) ? null : At(r, 3),
            string.Equals(At(r, 4), "TRUE", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(At(r, 4), "Enabled", StringComparison.OrdinalIgnoreCase))).ToArray();

    private static string At(IReadOnlyList<string> row, int i) => i < row.Count ? row[i].Trim() : string.Empty;
}
