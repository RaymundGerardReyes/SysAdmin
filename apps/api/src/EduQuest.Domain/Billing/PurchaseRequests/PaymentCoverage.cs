using EduQuest.Domain.Billing.Payments;

namespace EduQuest.Domain.Billing.PurchaseRequests;

public sealed record LedgerCoverage(
    Guid PaymentId,
    DateOnly PeriodStart,
    DateOnly PeriodEnd,
    PaymentStatus EntryStatus,
    Guid? VoidedPaymentId);

public static class PaymentCoverage
{
    /// <summary>
    /// A bill is paid when a payment that was not voided covers its due date. A period that merely ends
    /// on the due date belongs to the previous bill.
    /// </summary>
    public static bool IsPaid(DateOnly dueDate, IReadOnlyCollection<LedgerCoverage> entries)
    {
        var voided = entries.Where(e => e.VoidedPaymentId.HasValue).Select(e => e.VoidedPaymentId!.Value).ToHashSet();
        return entries.Any(e =>
            e.EntryStatus == PaymentStatus.Recorded &&
            !voided.Contains(e.PaymentId) &&
            e.PeriodStart <= dueDate &&
            (e.PeriodEnd > dueDate || e.PeriodStart == dueDate));
    }
}
