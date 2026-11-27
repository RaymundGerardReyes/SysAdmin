using EduQuest.Domain.Common;

namespace EduQuest.Application.Abstractions.Persistence;

public interface IUnitOfWork
{
    /// <summary>
    /// Executes an operation inside a PostgreSQL transaction compatible with Npgsql retry execution strategies.
    /// Commits only when the delegate returns a result indicating commit approval; otherwise rolls back cleanly.
    /// </summary>
    Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<(TResult Result, bool ShouldCommit)>> operation,
        CancellationToken ct);

    /// <summary>
    /// Stages a domain event into outbox.outbox_messages inside the current DbContext transaction
    /// for commands that coordinate across entities without a single aggregate raising the event.
    /// </summary>
    void StageDomainEvent(IDomainEvent domainEvent);

    /// <summary>
    /// Persists pending entity changes, invoking all 4 EF Core interceptors.
    /// Translates DbUpdateConcurrencyException into OptimisticConcurrencyException.
    /// </summary>
    Task<int> SaveChangesAsync(CancellationToken ct);
}
