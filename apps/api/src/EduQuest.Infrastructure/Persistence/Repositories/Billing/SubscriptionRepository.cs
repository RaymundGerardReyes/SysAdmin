using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Billing;

public sealed class SubscriptionRepository(EduQuestDbContext dbContext) : ISubscriptionRepository
{
    public Task<Subscription?> GetByIdAsync(Guid id, CancellationToken ct) =>
        dbContext.Subscriptions.FirstOrDefaultAsync(s => s.Id == id, ct);

    public async Task<SubscriptionBusinessId> NextBusinessIdAsync(CancellationToken ct)
    {
        var seq = await dbContext.Database
            .SqlQueryRaw<long>("SELECT nextval('billing.subscription_business_id_seq') AS \"Value\"")
            .SingleAsync(ct);
        return SubscriptionBusinessId.FromSequence(seq);
    }

    public Task<bool> ExistsByBusinessIdAsync(SubscriptionBusinessId businessId, CancellationToken ct) =>
        dbContext.Subscriptions.AsNoTracking().AnyAsync(s => s.BusinessId == businessId, ct);

    public async Task<IReadOnlyList<Subscription>> ListAllAsync(SubscriptionStatus? status, CancellationToken ct)
    {
        var query = dbContext.Subscriptions.AsNoTracking().AsQueryable();
        if (status.HasValue)
            query = query.Where(s => s.Status == status.Value);

        return await query.OrderBy(s => s.BusinessId).ToListAsync(ct);
    }

    public async Task<SubscriptionDueSummaryDto?> GetDueSummaryByIdAsync(Guid id, DateOnly today, CancellationToken ct)
    {
        var row = await (
            from sub in dbContext.Subscriptions.AsNoTracking()
            join svc in dbContext.Services.AsNoTracking() on sub.ServiceId equals svc.Id
            where sub.Id == id
            select new { Subscription = sub, ServiceName = svc.Name })
            .FirstOrDefaultAsync(ct);

        if (row is null) return null;
        var names = await ActorDisplayNameResolver.ResolveAsync(dbContext, [row.Subscription.CreatedByActorId], ct);
        return MapSummary(row.Subscription, row.ServiceName, today, names);
    }

    public async Task<IReadOnlyList<SubscriptionDueSummaryDto>> ListDueSummariesAsync(
        Guid? serviceId,
        SubscriptionStatus? status,
        DateOnly today,
        CancellationToken ct)
    {
        var query = dbContext.Subscriptions.AsNoTracking().AsQueryable();
        if (serviceId.HasValue)
            query = query.Where(s => s.ServiceId == serviceId.Value);
        if (status.HasValue)
            query = query.Where(s => s.Status == status.Value);

        var rows = await (
            from sub in query
            join svc in dbContext.Services.AsNoTracking() on sub.ServiceId equals svc.Id
            orderby sub.VerifiedNextDueDate, sub.Id
            select new { Subscription = sub, ServiceName = svc.Name })
            .ToListAsync(ct);

        var names = await ActorDisplayNameResolver.ResolveAsync(
            dbContext,
            rows.Select(r => r.Subscription.CreatedByActorId),
            ct);

        return rows.Select(r => MapSummary(r.Subscription, r.ServiceName, today, names)).ToArray();
    }

    public Task AddAsync(Subscription subscription, CancellationToken ct) =>
        dbContext.Subscriptions.AddAsync(subscription, ct).AsTask();

    private static SubscriptionDueSummaryDto MapSummary(
        Subscription sub,
        string serviceName,
        DateOnly today,
        IReadOnlyDictionary<string, string> actorNames)
    {
        var calculated = BillingDueStatusCalculator.Calculate(
            today,
            sub.VerifiedNextDueDate,
            sub.VerificationStatus,
            sub.Status);

        return new SubscriptionDueSummaryDto(
            sub.Id,
            sub.BusinessId.Value,
            sub.ServiceId,
            serviceName,
            sub.PlanName,
            sub.Cycle.ToString(),
            sub.ExpectedAmount,
            sub.CurrencyCode,
            sub.Status.ToString(),
            sub.VerificationStatus.ToString(),
            sub.VerifiedNextDueDate,
            calculated.ToString(),
            sub.RowVersion,
            sub.CreatedByActorId,
            ActorDisplayNameResolver.Lookup(actorNames, sub.CreatedByActorId),
            sub.CreatedAtUtc);
    }
}
