using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Billing.PurchaseRequests;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Billing;

public sealed class PurchaseRequestProfileRepository(EduQuestDbContext dbContext) : IPurchaseRequestProfileRepository
{
    public Task<PurchaseRequestProfile?> GetBySubscriptionIdAsync(Guid subscriptionId, CancellationToken ct) =>
        dbContext.PurchaseRequestProfiles.FirstOrDefaultAsync(p => p.SubscriptionId == subscriptionId, ct);

    public Task AddAsync(PurchaseRequestProfile profile, CancellationToken ct) =>
        dbContext.PurchaseRequestProfiles.AddAsync(profile, ct).AsTask();
}
