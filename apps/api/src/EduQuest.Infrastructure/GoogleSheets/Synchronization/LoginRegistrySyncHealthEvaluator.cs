namespace EduQuest.Infrastructure.GoogleSheets.Synchronization;

internal static class LoginRegistrySyncHealthEvaluator
{
    public static readonly TimeSpan StaleThreshold = TimeSpan.FromHours(1);

    public static string Evaluate(int shadowRowCount, DateTimeOffset? lastObservedAtUtc, DateTimeOffset utcNow)
    {
        if (shadowRowCount <= 0 || lastObservedAtUtc is null)
            return "AwaitingFirstSync";

        return (utcNow - lastObservedAtUtc.Value) <= StaleThreshold ? "Healthy" : "Stale";
    }
}
