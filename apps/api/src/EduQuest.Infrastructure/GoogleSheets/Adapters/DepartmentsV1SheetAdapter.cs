namespace EduQuest.Infrastructure.GoogleSheets.Adapters;

public sealed record CanonicalDepartmentSheetRow(
    int RowNumber,
    string DepartmentBusinessId,
    string Name,
    string? Description,
    string? ParentDepartmentBusinessId,
    string Status);

public static class DepartmentsV1SheetAdapter
{
    public static IReadOnlyList<CanonicalDepartmentSheetRow> ParseRows(IReadOnlyList<IReadOnlyList<string>> rows) =>
        rows.Select((r, idx) => new CanonicalDepartmentSheetRow(
            idx + 2,
            At(r, 0),
            At(r, 1),
            NullIfEmpty(At(r, 2)),
            NullIfEmpty(At(r, 3)),
            At(r, 4))).ToArray();

    private static string At(IReadOnlyList<string> row, int i) => i < row.Count ? row[i].Trim() : string.Empty;
    private static string? NullIfEmpty(string s) => string.IsNullOrWhiteSpace(s) ? null : s;
}
