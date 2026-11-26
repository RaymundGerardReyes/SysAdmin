namespace EduQuest.Infrastructure.GoogleSheets.Adapters;

public sealed record CanonicalEmployeeSheetRow(
    int RowNumber,
    string EmployeeBusinessId,
    string FirstName,
    string? MiddleName,
    string LastName,
    string? Suffix,
    string WorkEmail,
    string DepartmentBusinessId,
    string JobTitle,
    string StartDate,
    string? EndDate,
    string Status);

public static class EmployeesV1SheetAdapter
{
    public static IReadOnlyList<CanonicalEmployeeSheetRow> ParseRows(IReadOnlyList<IReadOnlyList<string>> rows) =>
        rows.Select((r, idx) => new CanonicalEmployeeSheetRow(
            idx + 2,
            At(r, 0),
            At(r, 1),
            NullIfEmpty(At(r, 2)),
            At(r, 3),
            NullIfEmpty(At(r, 4)),
            At(r, 5),
            At(r, 6),
            At(r, 7),
            At(r, 8),
            NullIfEmpty(At(r, 9)),
            At(r, 10))).ToArray();

    private static string At(IReadOnlyList<string> row, int i) => i < row.Count ? row[i].Trim() : string.Empty;
    private static string? NullIfEmpty(string s) => string.IsNullOrWhiteSpace(s) ? null : s;
}
