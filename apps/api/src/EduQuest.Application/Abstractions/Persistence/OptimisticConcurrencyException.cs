namespace EduQuest.Application.Abstractions.Persistence;

/// <summary>
/// Persistence-agnostic concurrency exception translated from EF Core DbUpdateConcurrencyException
/// inside EduQuest.Infrastructure.Persistence.UnitOfWork.
/// </summary>
public sealed class OptimisticConcurrencyException : Exception
{
    public OptimisticConcurrencyException(
        string message,
        string? entityType = null,
        string? entityId = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        EntityType = entityType;
        EntityId = entityId;
    }

    public string? EntityType { get; }
    public string? EntityId { get; }
}
