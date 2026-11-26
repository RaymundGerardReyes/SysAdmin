using EduQuest.Domain.Common;
using EduQuest.Infrastructure.Persistence.Outbox;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Context;

public sealed partial class EduQuestDbContext(DbContextOptions<EduQuestDbContext> options)
    : DbContext(options)
{
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(EduQuestDbContext).Assembly);

        // Enforce RowVersion concurrency tokens uniformly across every IOptimisticConcurrency entity.
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(IOptimisticConcurrency).IsAssignableFrom(entityType.ClrType))
            {
                modelBuilder.Entity(entityType.ClrType)
                    .Property(nameof(IOptimisticConcurrency.RowVersion))
                    .HasColumnName("row_version")
                    .IsConcurrencyToken();
            }
        }
    }
}
