namespace EduQuest.Infrastructure.Persistence.Outbox;

public enum IdempotencyRecordStatus
{
    InProgress = 1,
    Completed = 2
}

public sealed class IdempotencyRecord
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public string ActorId { get; init; } = "anonymous";
    public required string IdempotencyKey { get; init; }
    public required string CommandName { get; init; }
    public required string RequestHash { get; init; }
    public IdempotencyRecordStatus Status { get; set; } = IdempotencyRecordStatus.InProgress;
    public string? ResponseJson { get; set; }
    public DateTimeOffset CreatedAtUtc { get; init; }
    public DateTimeOffset LeaseExpiresAtUtc { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
}
