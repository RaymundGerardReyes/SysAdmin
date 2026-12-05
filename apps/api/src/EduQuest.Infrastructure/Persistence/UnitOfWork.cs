using System.Text.Json;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using EduQuest.Infrastructure.Persistence.Context;
using EduQuest.Infrastructure.Persistence.Governance;
using EduQuest.Infrastructure.Persistence.Outbox;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence;

public sealed class UnitOfWork(
    EduQuestDbContext dbContext,
    ChangeSetAuditCollector auditCollector,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IUnitOfWork
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public void StageDomainEvent(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        var utcNow = timeProvider.GetUtcNow();
        var correlationId = string.IsNullOrWhiteSpace(actorContext.CorrelationId)
            ? Guid.CreateVersion7().ToString("N")
            : actorContext.CorrelationId;
        var eventType = domainEvent.GetType();

        dbContext.Set<OutboxMessage>().Add(new OutboxMessage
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
    public Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<(TResult Result, bool ShouldCommit)>> operation,
        CancellationToken ct)
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();

        return strategy.ExecuteAsync(async token =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(token);
            try
            {
                var (result, shouldCommit) = await operation(token);

                if (shouldCommit)
                {
                    await transaction.CommitAsync(token);
                }
                else
                {
                    await transaction.RollbackAsync(token);
                    auditCollector.Clear();
                    dbContext.ChangeTracker.Clear();
                }

                return result;
            }
            catch
            {
                try { await transaction.RollbackAsync(CancellationToken.None); } catch { }
                auditCollector.Clear();
                dbContext.ChangeTracker.Clear();
                throw;
            }
        }, ct);
    }

    public async Task<int> SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            auditCollector.CapturePendingChanges(dbContext);
            return await dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            var entry = ex.Entries.FirstOrDefault();
            var entityType = entry?.Metadata.ClrType.Name;
            var primaryKey = entry?.Properties
                .FirstOrDefault(p => p.Metadata.IsPrimaryKey())
                ?.CurrentValue?.ToString();

            throw new OptimisticConcurrencyException(
                "Optimistic concurrency token mismatch detected during persistence.",
                entityType,
                primaryKey,
                ex);
        }
    }
}
