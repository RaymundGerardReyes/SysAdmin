namespace EduQuest.Domain.Migration.Sync;

public sealed record LoginRegistrySyncRun(
    Guid SyncRunId,
    string Mode,
    int ObservedRows,
    int AppliedChanges,
    int RevokedSessions,
    DateTimeOffset CompletedAtUtc);
