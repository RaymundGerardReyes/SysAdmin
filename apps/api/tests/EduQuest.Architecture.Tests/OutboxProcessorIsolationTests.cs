using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Governance.SectionVisibility;
using EduQuest.Infrastructure.Persistence.Outbox;
using EduQuest.Infrastructure.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace EduQuest.Architecture.Tests;

public sealed class OutboxProcessorIsolationTests
{
    [Fact]
    public async Task ProcessNextBatchAsync_ShouldIsolateScopePerHandler_AndPropagateCorrelationAndSystemActor()
    {
        var tracker = new ScopeProbeTracker();
        var repo = new InMemoryOutboxRepository(
        [
            new OutboxMessageBatchItem(
                Guid.CreateVersion7(),
                "EduQuest.Test.DualConsumerEvent",
                "{}",
                "corr-ws1-isolation",
                AttemptCount: 1,
                DateTimeOffset.UtcNow)
        ]);

        var services = new ServiceCollection();
        services.AddSingleton<IOutboxRepository>(repo);
        services.AddSingleton(tracker);
        services.AddScoped<CurrentActorContext>();
        services.AddScoped<ICurrentActorContext>(sp => sp.GetRequiredService<CurrentActorContext>());
        services.AddScoped<ICurrentActorContextAccessor>(sp => sp.GetRequiredService<CurrentActorContext>());
        services.AddScoped<IOutboxEventHandler, ProbeHandlerA>();
        services.AddScoped<IOutboxEventHandler, ProbeHandlerB>();

        await using var provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true
        });

        var processor = new OutboxProcessor(
            provider.GetRequiredService<IServiceScopeFactory>(),
            TimeProvider.System,
            NullLogger<OutboxProcessor>.Instance);

        var processed = await processor.ProcessNextBatchAsync();

        Assert.Equal(1, processed);
        Assert.Single(repo.ProcessedIds);
        Assert.Equal(2, tracker.ObservedActors.Count);
        Assert.NotEqual(tracker.ObservedActorContextHashes[0], tracker.ObservedActorContextHashes[1]);
        Assert.All(tracker.ObservedActors, a =>
        {
            Assert.Equal("system:outbox", a.ActorId);
            Assert.Equal("SystemWorker", a.ActorType);
            Assert.Equal("corr-ws1-isolation", a.CorrelationId);
        });
    }

    [Fact]
    public async Task ProcessNextBatchAsync_ShouldDeadLetterMessage_WhenMaxAttemptsReached()
    {
        var repo = new InMemoryOutboxRepository(
        [
            new OutboxMessageBatchItem(
                Guid.CreateVersion7(),
                "EduQuest.Test.FailingEvent",
                "{}",
                "corr-ws1-dlq",
                AttemptCount: 5,
                DateTimeOffset.UtcNow)
        ]);

        var services = new ServiceCollection();
        services.AddSingleton<IOutboxRepository>(repo);
        services.AddScoped<IOutboxEventHandler, AlwaysFailingOutboxHandler>();

        await using var provider = services.BuildServiceProvider();
        var processor = new OutboxProcessor(
            provider.GetRequiredService<IServiceScopeFactory>(),
            TimeProvider.System,
            NullLogger<OutboxProcessor>.Instance);

        await processor.ProcessNextBatchAsync();

        Assert.Empty(repo.ProcessedIds);
        Assert.Single(repo.DeadLetteredIds);
        Assert.Null(repo.LastNextAttemptAtUtc);
    }

    [Fact]
    public void DocumentSectionVisibility_HideAndRestore_ShouldRaiseHeadingSectionVisibilityChangedDomainEvent()
    {
        var now = DateTimeOffset.UtcNow;
        var section = DocumentSectionVisibility.CreateHidden(
            "ops-handbook",
            SectionHierarchyPath.Create("sec-1"),
            "1. Operations",
            "Redacted for governance review",
            "usr-gov-1",
            now);

        Assert.Single(section.DomainEvents);
        var hiddenEvent = Assert.IsType<HeadingSectionVisibilityChangedDomainEvent>(section.DomainEvents.Single());
        Assert.True(hiddenEvent.IsHidden);
        Assert.Equal("sec-1", hiddenEvent.SectionPath);

        section.ClearDomainEvents();
        section.Restore(new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "sec-1" }, "usr-gov-1", now.AddMinutes(5));

        var restoredEvent = Assert.IsType<HeadingSectionVisibilityChangedDomainEvent>(section.DomainEvents.Single());
        Assert.False(restoredEvent.IsHidden);
    }

    private sealed class ScopeProbeTracker
    {
        public List<(string ActorId, string ActorType, string CorrelationId)> ObservedActors { get; } = [];
        public List<int> ObservedActorContextHashes { get; } = [];
    }

    private sealed class ProbeHandlerA(ICurrentActorContext actor, ScopeProbeTracker tracker) : IOutboxEventHandler
    {
        public string EventTypeFullName => "EduQuest.Test.DualConsumerEvent";
        public Task HandleAsync(string payloadJson, string correlationId, CancellationToken ct)
        {
            tracker.ObservedActors.Add((actor.ActorId, actor.ActorType, actor.CorrelationId));
            tracker.ObservedActorContextHashes.Add(actor.GetHashCode());
            return Task.CompletedTask;
        }
    }

    private sealed class ProbeHandlerB(ICurrentActorContext actor, ScopeProbeTracker tracker) : IOutboxEventHandler
    {
        public string EventTypeFullName => "EduQuest.Test.DualConsumerEvent";
        public Task HandleAsync(string payloadJson, string correlationId, CancellationToken ct)
        {
            tracker.ObservedActors.Add((actor.ActorId, actor.ActorType, actor.CorrelationId));
            tracker.ObservedActorContextHashes.Add(actor.GetHashCode());
            return Task.CompletedTask;
        }
    }

    private sealed class AlwaysFailingOutboxHandler : IOutboxEventHandler
    {
        public string EventTypeFullName => "EduQuest.Test.FailingEvent";
        public Task HandleAsync(string payloadJson, string correlationId, CancellationToken ct) =>
            throw new InvalidOperationException("Simulated downstream failure.");
    }

    private sealed class InMemoryOutboxRepository(IReadOnlyList<OutboxMessageBatchItem> seed) : IOutboxRepository
    {
        public List<Guid> ProcessedIds { get; } = [];
        public List<Guid> DeadLetteredIds { get; } = [];
        public DateTimeOffset? LastNextAttemptAtUtc { get; private set; }

        public Task<IReadOnlyList<OutboxMessageBatchItem>> ClaimPendingBatchAsync(
            int batchSize, DateTimeOffset utcNow, CancellationToken ct) => Task.FromResult(seed);

        public Task MarkProcessedAsync(Guid outboxMessageId, DateTimeOffset processedAtUtc, CancellationToken ct)
        {
            ProcessedIds.Add(outboxMessageId);
            return Task.CompletedTask;
        }

        public Task MarkRetryOrDeadLetterAsync(
            Guid outboxMessageId,
            int attemptCount,
            string errorMessage,
            DateTimeOffset? nextAttemptAtUtc,
            DateTimeOffset? deadLetteredAtUtc,
            CancellationToken ct)
        {
            LastNextAttemptAtUtc = nextAttemptAtUtc;
            if (deadLetteredAtUtc.HasValue)
            {
                DeadLetteredIds.Add(outboxMessageId);
            }
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<DeadLetterOutboxItemDto>> ListDeadLetteredAsync(int limit, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<DeadLetterOutboxItemDto>>(Array.Empty<DeadLetterOutboxItemDto>());

        public Task<bool> RequeueDeadLetterAsync(Guid outboxMessageId, DateTimeOffset utcNow, CancellationToken ct) =>
            Task.FromResult(false);
    }
}
