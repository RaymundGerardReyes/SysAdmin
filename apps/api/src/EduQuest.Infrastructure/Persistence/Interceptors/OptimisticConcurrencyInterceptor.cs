using EduQuest.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace EduQuest.Infrastructure.Persistence.Interceptors;

public sealed class OptimisticConcurrencyInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        AdvanceConcurrencyTokens(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        AdvanceConcurrencyTokens(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void AdvanceConcurrencyTokens(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        foreach (var entry in context.ChangeTracker.Entries<IOptimisticConcurrency>())
        {
            if (entry.State != EntityState.Modified)
            {
                continue;
            }

            var versionProp = entry.Property(x => x.RowVersion);
            if (versionProp.OriginalValue <= 0)
            {
                throw new InvalidOperationException(
                    $"Modified entity '{entry.Metadata.ClrType.Name}' is missing a valid original RowVersion concurrency token.");
            }

            // Preserve OriginalValue for the SQL WHERE clause while advancing CurrentValue for SET.
            var expectedOriginal = versionProp.OriginalValue;
            entry.Entity.IncrementRowVersion();
            versionProp.OriginalValue = expectedOriginal;
            versionProp.IsModified = true;
        }
    }
}
