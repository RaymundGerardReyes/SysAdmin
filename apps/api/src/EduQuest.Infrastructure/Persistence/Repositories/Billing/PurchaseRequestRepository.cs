using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Billing.PurchaseRequests;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Billing;

public sealed class PurchaseRequestRepository(EduQuestDbContext dbContext) : IPurchaseRequestRepository
{
    public Task<PurchaseRequest?> GetByIdAsync(Guid id, CancellationToken ct) =>
        dbContext.PurchaseRequests.FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<IReadOnlyList<PurchaseRequestDto>> ListBySubscriptionAsync(Guid subscriptionId, CancellationToken ct)
    {
        var rows = await dbContext.PurchaseRequests.AsNoTracking()
            .Where(r => r.SubscriptionId == subscriptionId)
            .OrderByDescending(r => r.DueDate)
            .ThenByDescending(r => r.CreatedAtUtc)
            .Take(50)
            .ToListAsync(ct);
        var names = await ActorDisplayNameResolver.ResolveAsync(dbContext, rows.Select(r => r.CreatedByActorId), ct);

        return rows.Select(r => new PurchaseRequestDto(
            r.Id,
            r.BusinessId,
            r.SubscriptionId,
            r.DueDate,
            r.Reference,
            r.Amount,
            r.CurrencyCode,
            r.Status.ToString(),
            r.StatusReason,
            r.ZohoRequestNumber,
            r.NextAttemptAtUtc,
            r.CanRetry,
            r.RowVersion,
            r.CreatedByActorId,
            ActorDisplayNameResolver.Lookup(names, r.CreatedByActorId),
            r.CreatedAtUtc)).ToArray();
    }
}
