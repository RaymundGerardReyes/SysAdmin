using System.Text.Json;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using EduQuest.Infrastructure.Persistence.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace EduQuest.Infrastructure.Persistence.Interceptors;

public sealed class DomainEventOutboxInterceptor(
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : SaveChangesInterceptor
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        ConvertDomainEventsToOutbox(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        ConvertDomainEventsToOutbox(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void ConvertDomainEventsToOutbox(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var aggregates = context.ChangeTracker
            .Entries<IAggregateRoot>()
            .Select(e => e.Entity)
            .Where(a => a.DomainEvents.Count > 0)
            .ToArray();

        if (aggregates.Length == 0)
        {
            return;
        }

        var utcNow = timeProvider.GetUtcNow();
        var correlationId = string.IsNullOrWhiteSpace(actorContext.CorrelationId)
            ? Guid.CreateVersion7().ToString("N")
            : actorContext.CorrelationId;

        var outboxMessages = new List<OutboxMessage>();

        foreach (var aggregate in aggregates)
        {
            foreach (var domainEvent in aggregate.DomainEvents)
            {
                var eventType = domainEvent.GetType();
                outboxMessages.Add(new OutboxMessage
                {
                    Id = domainEvent.EventId,
                    EventType = eventType.FullName ?? eventType.Name,
                    PayloadJson = JsonSerializer.Serialize(domainEvent, eventType, SerializerOptions),
                    CorrelationId = correlationId,
                    OccurredAtUtc = domainEvent.OccurredAtUtc,
                    CreatedAtUtc = utcNow,
                    NextAttemptAtUtc = utcNow
                });
            }

            aggregate.ClearDomainEvents();
        }

        context.Set<OutboxMessage>().AddRange(outboxMessages);
    }
}
