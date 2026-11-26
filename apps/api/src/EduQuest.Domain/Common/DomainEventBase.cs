namespace EduQuest.Domain.Common;

public abstract record DomainEventBase(DateTimeOffset OccurredAtUtc) : IDomainEvent
{
    public Guid EventId { get; } = Guid.CreateVersion7();
}
