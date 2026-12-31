using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace EduQuest.Infrastructure.Persistence.Interceptors;

public sealed class AuditableEntityInterceptor(
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        StampAuditableEntities(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        StampAuditableEntities(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void StampAuditableEntities(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var utcNow = timeProvider.GetUtcNow();
        var actorId = string.IsNullOrWhiteSpace(actorContext.ActorId)
            ? "system"
            : actorContext.ActorId;

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified))
            {
                continue;
            }

            // Use reflection-free helper dispatch via dynamic check on generic AuditableEntity<TId> methods.
            var entityType = entry.Entity.GetType();
            if (!IsAuditableEntity(entityType))
            {
                continue;
            }

            if (entry.State == EntityState.Added)
            {
                entry.Property("CreatedAtUtc").CurrentValue = utcNow;
                entry.Property("CreatedByActorId").CurrentValue = actorId;
                var updatedAt = entry.Property("UpdatedAtUtc");
                if (!updatedAt.Metadata.IsNullable && updatedAt.CurrentValue is null)
                {
                    updatedAt.CurrentValue = utcNow;
                }

                var updatedBy = entry.Property("UpdatedByActorId");
                if (!updatedBy.Metadata.IsNullable && updatedBy.CurrentValue is null)
                {
                    updatedBy.CurrentValue = actorId;
                }
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property("CreatedAtUtc").IsModified = false;
                entry.Property("CreatedByActorId").IsModified = false;
                entry.Property("UpdatedAtUtc").CurrentValue = utcNow;
                entry.Property("UpdatedByActorId").CurrentValue = actorId;
            }
        }
    }

    private static bool IsAuditableEntity(Type type)
    {
        for (var current = type; current is not null && current != typeof(object); current = current.BaseType)
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(AuditableEntity<>))
            {
                return true;
            }
        }

        return false;
    }
}
