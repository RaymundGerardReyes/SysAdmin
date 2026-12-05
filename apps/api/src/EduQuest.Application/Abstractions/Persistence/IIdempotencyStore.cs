namespace EduQuest.Application.Abstractions.Persistence;

public enum IdempotencyBeginStatus
{
    Acquired = 1,
    CompletedReplay = 2,
    PayloadMismatch = 3,
    InProgressConflict = 4
}

public sealed record IdempotencyBeginResult(
    IdempotencyBeginStatus Status,
    string? CachedResponseJson = null);

public interface IIdempotencyStore
{
    Task<IdempotencyBeginResult> TryBeginAsync(
        string actorId,
        string idempotencyKey,
        string commandName,
        string requestHash,
        TimeSpan leaseDuration,
        CancellationToken ct);

    Task MarkCompletedAsync(
        string actorId,
        string idempotencyKey,
        string commandName,
        string responseJson,
        CancellationToken ct);

    Task ReleaseAsync(
        string actorId,
        string idempotencyKey,
        string commandName,
        CancellationToken ct);
}
