using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Infrastructure.Persistence.Context;
using EduQuest.Infrastructure.Persistence.Governance;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence;

public sealed class UnitOfWork(
    EduQuestDbContext dbContext,
    ChangeSetAuditCollector auditCollector)
    : IUnitOfWork
{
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
                await transaction.RollbackAsync(CancellationToken.None);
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
