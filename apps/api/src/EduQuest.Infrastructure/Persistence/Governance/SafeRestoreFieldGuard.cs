namespace EduQuest.Infrastructure.Persistence.Governance;

internal static class SafeRestoreFieldGuard
{
    public static bool AllSupported(
        IReadOnlyDictionary<string, string?> fieldValuesJson,
        HashSet<string> supportedFields) =>
        fieldValuesJson.Count > 0 && fieldValuesJson.Keys.All(supportedFields.Contains);
}
