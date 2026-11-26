using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Common;

namespace EduQuest.Domain.Billing.Payments;

/// <summary>
/// Strictly append-only payment ledger entry.
/// Voiding an existing payment inserts a compensating VoidEntry row referencing VoidedPaymentId (zero UPDATEs).
/// </summary>
public sealed class Payment : AggregateRoot<Guid>
{
    private Payment(
        Guid id,
        PaymentBusinessId businessId,
        Guid subscriptionId,
        Money amount,
        BillingPeriod coveredPeriod,
        DateOnly paidOnDate,
        string paymentMethod,
        string? referenceNumber,
        PaymentStatus entryStatus,
        Guid? voidedPaymentId,
        string? voidReason,
        DateTimeOffset recordedAtUtc,
        string recordedByActorId)
        : base(id)
    {
        BusinessId = businessId;
        SubscriptionId = subscriptionId;
        Amount = amount;
        CoveredPeriod = coveredPeriod;
        PaidOnDate = paidOnDate;
        PaymentMethod = paymentMethod;
        ReferenceNumber = referenceNumber;
        EntryStatus = entryStatus;
        VoidedPaymentId = voidedPaymentId;
        VoidReason = voidReason;
        RecordedAtUtc = recordedAtUtc;
        RecordedByActorId = recordedByActorId;
    }

    private Payment()
    {
        BusinessId = default!;
        Amount = default!;
        CoveredPeriod = default!;
        PaymentMethod = string.Empty;
        RecordedByActorId = string.Empty;
    }

    public PaymentBusinessId BusinessId { get; private set; }
    public Guid SubscriptionId { get; private set; }
    public Money Amount { get; private set; }
    public BillingPeriod CoveredPeriod { get; private set; }
    public DateOnly PaidOnDate { get; private set; }
    public string PaymentMethod { get; private set; }
    public string? ReferenceNumber { get; private set; }
    public PaymentStatus EntryStatus { get; private set; }
    public Guid? VoidedPaymentId { get; private set; }
    public string? VoidReason { get; private set; }
    public DateTimeOffset RecordedAtUtc { get; private set; }
    public string RecordedByActorId { get; private set; }

    public static Payment Record(
        PaymentBusinessId businessId,
        Subscription subscription,
        Money amount,
        BillingPeriod coveredPeriod,
        DateOnly paidOnDate,
        string paymentMethod,
        string? referenceNumber,
        string recordedByActorId,
        DateTimeOffset utcNow)
    {
        ArgumentNullException.ThrowIfNull(subscription);
        subscription.EnsureEligibleForPayment();

        if (!string.Equals(subscription.CurrencyCode, amount.CurrencyCode, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException(
                "PAYMENT_CURRENCY_MISMATCH",
                $"Payment currency '{amount.CurrencyCode}' must match subscription currency '{subscription.CurrencyCode}'.");
        }

        if (string.IsNullOrWhiteSpace(paymentMethod))
        {
            throw new DomainException("PAYMENT_METHOD_REQUIRED", "Payment method is required.");
        }

        if (string.IsNullOrWhiteSpace(recordedByActorId))
        {
            throw new DomainException("ACTOR_REQUIRED", "Recording actor ID is required.");
        }

        var payment = new Payment(
            Guid.CreateVersion7(),
            businessId,
            subscription.Id,
            amount,
            coveredPeriod,
            paidOnDate,
            paymentMethod.Trim(),
            string.IsNullOrWhiteSpace(referenceNumber) ? null : referenceNumber.Trim(),
            PaymentStatus.Recorded,
            voidedPaymentId: null,
            voidReason: null,
            utcNow,
            recordedByActorId.Trim());

        payment.RaiseDomainEvent(new PaymentRecordedDomainEvent(
            payment.Id,
            payment.BusinessId.Value,
            payment.SubscriptionId,
            payment.Amount.Amount,
            payment.Amount.CurrencyCode,
            payment.PaidOnDate,
            payment.RecordedByActorId,
            utcNow));

        return payment;
    }

    public static Payment CreateCompensatingVoid(
        Payment originalPayment,
        PaymentBusinessId voidBusinessId,
        string voidReason,
        string voidedByActorId,
        DateTimeOffset utcNow)
    {
        ArgumentNullException.ThrowIfNull(originalPayment);

        if (originalPayment.EntryStatus == PaymentStatus.VoidEntry)
        {
            throw new DomainException("CANNOT_VOID_A_VOID_ENTRY", "Cannot void an entry that is already a compensating void.");
        }

        if (string.IsNullOrWhiteSpace(voidReason))
        {
            throw new DomainException("VOID_REASON_REQUIRED", "An explicit audit reason is required to void a payment.");
        }

        var compensatingAmount = Money.CreateCompensatingVoid(originalPayment.Amount);
        var cleanReason = voidReason.Trim();
        var cleanActor = voidedByActorId.Trim();

        var voidEntry = new Payment(
            Guid.CreateVersion7(),
            voidBusinessId,
            originalPayment.SubscriptionId,
            compensatingAmount,
            originalPayment.CoveredPeriod,
            DateOnly.FromDateTime(utcNow.UtcDateTime),
            originalPayment.PaymentMethod,
            originalPayment.ReferenceNumber,
            PaymentStatus.VoidEntry,
            voidedPaymentId: originalPayment.Id,
            voidReason: cleanReason,
            utcNow,
            cleanActor);

        voidEntry.RaiseDomainEvent(new PaymentVoidedDomainEvent(
            voidEntry.Id,
            voidEntry.BusinessId.Value,
            originalPayment.Id,
            originalPayment.SubscriptionId,
            voidEntry.Amount.Amount,
            voidEntry.Amount.CurrencyCode,
            cleanReason,
            cleanActor,
            utcNow));

        return voidEntry;
    }
}
