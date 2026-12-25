using EduQuest.Domain.Common;

namespace EduQuest.Domain.Billing.Payments;

public sealed record PaymentRecordedDomainEvent(
    Guid PaymentId,
    string PaymentBusinessId,
    Guid SubscriptionId,
    decimal Amount,
    string CurrencyCode,
    DateOnly PaidOnDate,
    string RecordedByActorId,
    DateTimeOffset OccurredAtUtc)
    : DomainEventBase(OccurredAtUtc);
