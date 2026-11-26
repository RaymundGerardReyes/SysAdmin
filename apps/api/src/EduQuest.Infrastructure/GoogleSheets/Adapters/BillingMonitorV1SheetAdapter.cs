namespace EduQuest.Infrastructure.GoogleSheets.Adapters;

public sealed record CanonicalBillingMonitorSheetRow(
    int RowNumber,
    string SubscriptionBusinessId,
    string ServiceBusinessId,
    string PlanName,
    string Cycle,
    string ExpectedAmount,
    string CurrencyCode,
    string? VerifiedNextDueDate);

public static class BillingMonitorV1SheetAdapter
{
    public static IReadOnlyList<CanonicalBillingMonitorSheetRow> ParseRows(IReadOnlyList<IReadOnlyList<string>> rows) =>
        rows.Select((r, idx) => new CanonicalBillingMonitorSheetRow(
            idx + 2,
            At(r, 0),
            At(r, 1),
            At(r, 2),
            At(r, 3),
            At(r, 4),
            At(r, 5),
            string.IsNullOrWhiteSpace(At(r, 6)) ? null : At(r, 6))).ToArray();

    private static string At(IReadOnlyList<string> row, int i) => i < row.Count ? row[i].Trim() : string.Empty;
}
