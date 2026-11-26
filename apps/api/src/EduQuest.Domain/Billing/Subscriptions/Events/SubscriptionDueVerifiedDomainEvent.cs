using EduQuest.Domain.Common;

namespace EduQuest.Domain.Billing.Subscriptions;

public sealed record SubscriptionDueVerifiedDomainEvent(
    Guid SubscriptionId,
    string SubscriptionBusinessId,
    DateOnly VerifiedNextDueDate,
    BillingVerificationStatus VerificationStatus,
    string VerifiedByActorId,
    DateTimeOffset OccurredAtUtc)
    : DomainEventBase(OccurredAtUtc);
