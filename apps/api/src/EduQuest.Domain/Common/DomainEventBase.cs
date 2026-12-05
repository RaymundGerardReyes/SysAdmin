namespace EduQuest.Domain.Common;

public abstract record DomainEventBase(DateTimeOffset OccurredAtUtc) : IDomainEvent
{
    public Guid EventId { get; init; } = Guid.CreateVersion7();
}
