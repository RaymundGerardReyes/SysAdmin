using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Billing.PurchaseRequests;
using EduQuest.Domain.Common;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace EduQuest.Infrastructure.ZohoExpense;

/// <summary>
/// Saves each step in its own short transaction together with its audit entry, so no network call ever
/// happens while a transaction is open.
/// </summary>
public sealed class PurchaseRequestStore(IServiceScopeFactory scopeFactory, TimeProvider timeProvider)
{
    private const string ActorId = "system:purchase-requests";

    /// <summary>False when another worker already planned this bill.</summary>
    public async Task<bool> PlanAsync(BillSnapshot bill, PurchaseRequestBill copy, string? holdReason, CancellationToken ct)
    {
        await using var scope = CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
        try
        {
            await SaveAsync(scope.ServiceProvider, "Billing.PlanPurchaseRequest", async token =>
            {
                var sequence = await db.Database
                    .SqlQueryRaw<long>("SELECT nextval('billing.purchase_request_business_id_seq') AS \"Value\"")
                    .SingleAsync(token);
                var request = PurchaseRequest.Plan(
                    PurchaseRequest.BusinessIdFor(sequence), bill.Subscription.Id, bill.Subscription.BusinessId.Value,
                    bill.Subscription.VerifiedNextDueDate!.Value, copy);
                if (holdReason is not null) request.Hold(holdReason);
                db.PurchaseRequests.Add(request);
                return request;
            }, ct);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false;
        }
    }

    public async Task<IReadOnlyList<Guid>> ListClaimableAsync(CancellationToken ct)
    {
        await using var scope = CreateScope();
        var now = timeProvider.GetUtcNow();
        return await scope.ServiceProvider.GetRequiredService<EduQuestDbContext>().PurchaseRequests.AsNoTracking()
            .Where(r => (r.Status == PurchaseRequestStatus.Planned || r.Status == PurchaseRequestStatus.Sending
                    || r.Status == PurchaseRequestStatus.Checking || r.Status == PurchaseRequestStatus.Created)
                && (r.NextAttemptAtUtc == null || r.NextAttemptAtUtc <= now)
                && (r.LeaseUntilUtc == null || r.LeaseUntilUtc <= now))
            .OrderBy(r => r.DueDate).ThenBy(r => r.Id)
            .Select(r => r.Id)
            .Take(50)
            .ToListAsync(ct);
    }

    /// <summary>
    /// Applies one change. Returns null when another worker or person changed the request first, or when
    /// <paramref name="change"/> returns false.
    /// </summary>
    public async Task<PurchaseRequest?> ChangeAsync(
        Guid id, string auditName, long? expectedRowVersion, Func<PurchaseRequest, bool> change, CancellationToken ct)
    {
        await using var scope = CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
        try
        {
            return await SaveAsync(scope.ServiceProvider, auditName, async token =>
            {
                var request = await db.PurchaseRequests.SingleAsync(r => r.Id == id, token);
                var isCurrent = expectedRowVersion is null || request.RowVersion == expectedRowVersion;
                return isCurrent && change(request) ? request : null;
            }, ct);
        }
        catch (OptimisticConcurrencyException)
        {
            return null;
        }
    }

    private AsyncServiceScope CreateScope()
    {
        var scope = scopeFactory.CreateAsyncScope();
        var actor = scope.ServiceProvider.GetRequiredService<ICurrentActorContextAccessor>();
        actor.SetCorrelationId(Guid.CreateVersion7().ToString("N"));
        actor.SetAuthenticatedActor(new AuthenticatedActorSnapshot(ActorId, "SystemWorker", null, null, ["System"], []));
        return scope;
    }

    private async Task<PurchaseRequest?> SaveAsync(
        IServiceProvider services, string auditName, Func<CancellationToken, Task<PurchaseRequest?>> work, CancellationToken ct)
    {
        var unitOfWork = services.GetRequiredService<IUnitOfWork>();
        var audit = services.GetRequiredService<IAuditTrailWriter>();
        var actor = services.GetRequiredService<ICurrentActorContext>();
        return await unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            var request = await work(token);
            if (request is null) return ((PurchaseRequest?)null, false);

            await unitOfWork.SaveChangesAsync(token);
            await audit.StageSuccessAuditAsync(
                new CommandAuditContext(
                    auditName, string.Empty, null, nameof(PurchaseRequest), request.Id.ToString(),
                    actor.ActorId, actor.ActorType, actor.CorrelationId, null, timeProvider.GetUtcNow()),
                token);
            await unitOfWork.SaveChangesAsync(token);
            return (request, true);
        }, ct);
    }
}
