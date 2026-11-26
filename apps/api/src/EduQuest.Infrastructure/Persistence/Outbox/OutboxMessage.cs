namespace EduQuest.Infrastructure.Persistence.Outbox;

public sealed class OutboxMessage
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string EventType { get; init; }
    public required string PayloadJson { get; init; }
    public required string CorrelationId { get; init; }
    public DateTimeOffset OccurredAtUtc { get; init; }
    public DateTimeOffset CreatedAtUtc { get; init; }
    public DateTimeOffset? ProcessedAtUtc { get; set; }
    public DateTimeOffset? NextAttemptAtUtc { get; set; }
    public DateTimeOffset? DeadLetteredAtUtc { get; set; }
    public int AttemptCount { get; set; }
    public string? LastError { get; set; }
}
