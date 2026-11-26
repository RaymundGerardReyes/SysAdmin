namespace EduQuest.Application.Abstractions.Sheets;

public sealed record LoginRegistrySheetEntry(
    string UserBusinessId,
    string Email,
    bool DesiredEnabled);

public sealed record LoginRegistrySyncHealthDto(
    int TrackedShadowRowCount,
    DateTimeOffset? LastObservedAtUtc,
    string Status);

public sealed record LoginRegistrySyncResultDto(
    string Mode,
    int ObservedRows,
    int UpdatedShadowRows,
    int UpdatedUsers,
    int RevokedSessions,
    DateTimeOffset CompletedAtUtc);

public interface ILoginRegistrySyncService
{
    Task<LoginRegistrySyncResultDto> SynchronizeAsync(
        string mode,
        string? spreadsheetId,
        IReadOnlyList<LoginRegistrySheetEntry>? inlineRows,
        CancellationToken ct);

    Task<LoginRegistrySyncHealthDto> GetHealthAsync(CancellationToken ct);
}
