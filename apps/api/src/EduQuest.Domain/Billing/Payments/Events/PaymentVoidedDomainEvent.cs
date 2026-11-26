using EduQuest.Domain.Common;

namespace EduQuest.Domain.Billing.Payments;

public sealed record PaymentVoidedDomainEvent(
    Guid VoidEntryId,
    string VoidBusinessId,
    Guid OriginalPaymentId,
    Guid SubscriptionId,
    decimal OffsettingAmount,
    string CurrencyCode,
    string VoidReason,
    string VoidedByActorId,
    DateTimeOffset OccurredAtUtc)
    : DomainEventBase(OccurredAtUtc);
