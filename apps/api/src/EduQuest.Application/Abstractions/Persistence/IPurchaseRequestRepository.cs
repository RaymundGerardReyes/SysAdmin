using EduQuest.Domain.Billing.PurchaseRequests;

namespace EduQuest.Application.Abstractions.Persistence;

public sealed record PurchaseRequestDto(
    Guid Id,
    string BusinessId,
    Guid SubscriptionId,
    DateOnly DueDate,
    string Reference,
    decimal Amount,
    string CurrencyCode,
    string Status,
    string? StatusReason,
    string? ZohoRequestNumber,
    DateTimeOffset? NextAttemptAtUtc,
    bool CanRetry,
    long RowVersion,
    string CreatedByActorId,
    string CreatedByDisplayName,
    DateTimeOffset CreatedAtUtc);

public interface IPurchaseRequestRepository
{
    Task<PurchaseRequest?> GetByIdAsync(Guid id, CancellationToken ct);

    /// <summary>Newest bill first.</summary>
    Task<IReadOnlyList<PurchaseRequestDto>> ListBySubscriptionAsync(Guid subscriptionId, CancellationToken ct);
}
