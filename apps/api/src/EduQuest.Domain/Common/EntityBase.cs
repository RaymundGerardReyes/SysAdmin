namespace EduQuest.Domain.Common;

public abstract class EntityBase<TId> : IEquatable<EntityBase<TId>>
    where TId : notnull
{
    protected EntityBase(TId id)
    {
        Id = id;
    }

    // Parameterless constructor reserved strictly for EF Core materialization.
    protected EntityBase()
    {
        Id = default!;
    }

    public TId Id { get; protected init; }

    protected static void CheckRule(IBusinessRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);

        if (rule.IsBroken())
        {
            throw new DomainException(rule);
        }
    }

    public bool Equals(EntityBase<TId>? other)
    {
        if (other is null || other.GetType() != GetType())
        {
            return false;
        }

        return ReferenceEquals(this, other) || EqualityComparer<TId>.Default.Equals(Id, other.Id);
    }

    public override bool Equals(object? obj) => obj is EntityBase<TId> other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(GetType(), Id);

    public static bool operator ==(EntityBase<TId>? left, EntityBase<TId>? right) =>
        EqualityComparer<EntityBase<TId>>.Default.Equals(left, right);

    public static bool operator !=(EntityBase<TId>? left, EntityBase<TId>? right) => !(left == right);
}
