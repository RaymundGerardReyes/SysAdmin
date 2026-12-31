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

        modelBuilder.HasSequence<long>("subscription_business_id_seq", "billing")
            .StartsAt(1)
            .IncrementsBy(1);
        modelBuilder.HasSequence<long>("service_business_id_seq", "access")
            .StartsAt(1)
            .IncrementsBy(1);
        modelBuilder.HasSequence<long>("department_business_id_seq", "core")
            .StartsAt(1)
            .IncrementsBy(1);
        modelBuilder.HasSequence<long>("employee_business_id_seq", "core")
            .StartsAt(1)
            .IncrementsBy(1);
        modelBuilder.HasSequence<long>("user_business_id_seq", "identity")
            .StartsAt(1)
            .IncrementsBy(1);
        modelBuilder.HasSequence<long>("payment_business_id_seq", "billing")
            .StartsAt(1)
            .IncrementsBy(1);
        modelBuilder.HasSequence<long>("purchase_request_business_id_seq", "billing")
            .StartsAt(1)
            .IncrementsBy(1);
        modelBuilder.HasSequence<long>("crm_schedule_business_id_seq", "reporting")
            .StartsAt(1)
            .IncrementsBy(1);
        modelBuilder.HasSequence<long>("crm_delivery_business_id_seq", "reporting")
            .StartsAt(1)
            .IncrementsBy(1);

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
