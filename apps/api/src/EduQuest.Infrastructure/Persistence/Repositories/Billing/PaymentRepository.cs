using System.Text;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Billing.Payments;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Billing;

public sealed class PaymentRepository(EduQuestDbContext dbContext) : IPaymentRepository
{
    public Task<Payment?> GetByIdAsync(Guid id, CancellationToken ct) =>
        dbContext.Payments.FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<bool> ExistsByBusinessIdAsync(PaymentBusinessId businessId, CancellationToken ct) =>
        dbContext.Payments.AsNoTracking().AnyAsync(p => p.BusinessId == businessId, ct);

    public Task<bool> IsAlreadyVoidedAsync(Guid originalPaymentId, CancellationToken ct) =>
        dbContext.Payments.AsNoTracking().AnyAsync(p => p.VoidedPaymentId == originalPaymentId, ct);

    public async Task<CursorPage<PaymentLedgerItemDto>> ListHistoryAsync(
        Guid? subscriptionId,
        PaymentStatus? entryStatus,
        string? cursor,
        int limit,
        CancellationToken ct)
    {
        var query = dbContext.Payments.AsNoTracking().AsQueryable();

        if (subscriptionId.HasValue)
            query = query.Where(p => p.SubscriptionId == subscriptionId.Value);
        if (entryStatus.HasValue)
            query = query.Where(p => p.EntryStatus == entryStatus.Value);

        if (TryDecodeCursor(cursor, out var cursorDate, out var cursorId))
        {
            query = query.Where(p =>
                p.PaidOnDate < cursorDate ||
                (p.PaidOnDate == cursorDate && p.Id.CompareTo(cursorId) < 0));
        }

        var rows = await (
            from p in query
            join sub in dbContext.Subscriptions.AsNoTracking() on p.SubscriptionId equals sub.Id
            orderby p.PaidOnDate descending, p.Id descending
            select new PaymentLedgerItemDto(
                p.Id,
                p.BusinessId.Value,
                p.SubscriptionId,
                sub.BusinessId.Value,
                p.Amount.Amount,
                p.Amount.CurrencyCode,
                p.CoveredPeriod.StartDate,
                p.CoveredPeriod.EndDate,
                p.PaidOnDate,
                p.PaymentMethod,
                p.ReferenceNumber,
                p.EntryStatus.ToString(),
                p.VoidedPaymentId,
                p.VoidReason,
                p.RecordedAtUtc,
                p.RecordedByActorId))
            .Take(limit + 1)
            .ToListAsync(ct);

        var hasMore = rows.Count > limit;
        var items = hasMore ? rows.Take(limit).ToArray() : rows.ToArray();
        var nextCursor = hasMore && items.Length > 0
            ? EncodeCursor(items[^1].PaidOnDate, items[^1].Id)
            : null;

        return new CursorPage<PaymentLedgerItemDto>(items, nextCursor, hasMore);
    }

    public Task AddAsync(Payment payment, CancellationToken ct) =>
        dbContext.Payments.AddAsync(payment, ct).AsTask();

    private static string EncodeCursor(DateOnly paidOnDate, Guid id) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes($"{paidOnDate:yyyy-MM-dd}|{id:N}"))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static bool TryDecodeCursor(string? cursor, out DateOnly paidOnDate, out Guid id)
    {
        paidOnDate = default;
        id = default;
        if (string.IsNullOrWhiteSpace(cursor)) return false;

        try
        {
            var padded = cursor.Replace('-', '+').Replace('_', '/');
            padded = (padded.Length % 4) switch { 2 => padded + "==", 3 => padded + "=", _ => padded };
            var parts = Encoding.UTF8.GetString(Convert.FromBase64String(padded)).Split('|');
            if (parts.Length == 2 && DateOnly.TryParse(parts[0], out paidOnDate) && Guid.TryParse(parts[1], out id))
            {
                return true;
            }
        }
        catch
        {
        }

        return false;
    }
}
