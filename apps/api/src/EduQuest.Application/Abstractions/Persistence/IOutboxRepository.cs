namespace EduQuest.Application.Abstractions.Persistence;

public sealed record OutboxMessageBatchItem(
    Guid Id,
    string EventType,
    string PayloadJson,
    string CorrelationId,
    int AttemptCount,
    DateTimeOffset OccurredAtUtc);

public sealed record DeadLetterOutboxItemDto(
    Guid Id,
    string EventType,
    string PayloadJson,
    string CorrelationId,
    int AttemptCount,
    string? LastError,
    DateTimeOffset OccurredAtUtc,
    DateTimeOffset DeadLetteredAtUtc);

public interface IOutboxRepository
{
    Task<IReadOnlyList<OutboxMessageBatchItem>> ClaimPendingBatchAsync(
        int batchSize,
        DateTimeOffset utcNow,
        CancellationToken ct);

    Task MarkProcessedAsync(Guid outboxMessageId, DateTimeOffset processedAtUtc, CancellationToken ct);

    Task MarkRetryOrDeadLetterAsync(
        Guid outboxMessageId,
        int attemptCount,
        string errorMessage,
        DateTimeOffset? nextAttemptAtUtc,
        DateTimeOffset? deadLetteredAtUtc,
        CancellationToken ct);

    Task<IReadOnlyList<DeadLetterOutboxItemDto>> ListDeadLetteredAsync(int limit, CancellationToken ct);

    Task<bool> RequeueDeadLetterAsync(Guid outboxMessageId, DateTimeOffset utcNow, CancellationToken ct);
}
