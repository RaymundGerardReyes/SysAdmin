namespace EduQuest.Domain.Common;

public abstract class AuditableEntity<TId> : EntityBase<TId>, IOptimisticConcurrency
    where TId : notnull
{
    protected AuditableEntity(TId id)
        : base(id)
    {
        RowVersion = 1;
    }

    protected AuditableEntity()
    {
        CreatedByActorId = string.Empty;
    }

    public DateTimeOffset CreatedAtUtc { get; private set; }
    public string CreatedByActorId { get; private set; } = string.Empty;
    public DateTimeOffset? UpdatedAtUtc { get; private set; }
    public string? UpdatedByActorId { get; private set; }
    public long RowVersion { get; private set; }

    /// <summary>
    /// Invoked exclusively by AuditableEntityInterceptor during persistence.
    /// </summary>
    public void SetCreationAudit(DateTimeOffset utcNow, string actorId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actorId);
        CreatedAtUtc = utcNow;
        CreatedByActorId = actorId;
    }

    /// <summary>
    /// Invoked exclusively by AuditableEntityInterceptor during persistence.
    /// </summary>
    public void SetModificationAudit(DateTimeOffset utcNow, string actorId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actorId);
        UpdatedAtUtc = utcNow;
        UpdatedByActorId = actorId;
    }

    /// <summary>
    /// Invoked exclusively by OptimisticConcurrencyInterceptor during persistence.
    /// </summary>
    public void IncrementRowVersion()
    {
        checked
        {
            RowVersion++;
        }
    }
}
