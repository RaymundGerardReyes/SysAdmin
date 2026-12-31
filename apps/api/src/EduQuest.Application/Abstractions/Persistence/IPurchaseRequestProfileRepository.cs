using EduQuest.Domain.Billing.PurchaseRequests;

namespace EduQuest.Application.Abstractions.Persistence;

public interface IPurchaseRequestProfileRepository
{
    Task<PurchaseRequestProfile?> GetBySubscriptionIdAsync(Guid subscriptionId, CancellationToken ct);
    Task AddAsync(PurchaseRequestProfile profile, CancellationToken ct);
}
