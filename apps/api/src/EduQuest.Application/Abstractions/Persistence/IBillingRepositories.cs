using EduQuest.Domain.Billing.Payments;
using EduQuest.Domain.Billing.Subscriptions;

namespace EduQuest.Application.Abstractions.Persistence;

public sealed record SubscriptionDueSummaryDto(
    Guid Id,
    string BusinessId,
    Guid ServiceId,
    string ServiceName,
    string PlanName,
    string Cycle,
    decimal ExpectedAmount,
    string CurrencyCode,
    string SubscriptionStatus,
    string VerificationStatus,
    DateOnly? VerifiedNextDueDate,
    string CalculatedDueStatus,
    long RowVersion,
    string CreatedByActorId = "",
    string CreatedByDisplayName = "",
    DateTimeOffset? CreatedAtUtc = null);

public sealed record PaymentLedgerItemDto(
    Guid Id,
    string BusinessId,
    Guid SubscriptionId,
    string SubscriptionBusinessId,
    decimal Amount,
    string CurrencyCode,
    DateOnly PeriodStartDate,
    DateOnly PeriodEndDate,
    DateOnly PaidOnDate,
    string PaymentMethod,
    string? ReferenceNumber,
    string EntryStatus,
    Guid? VoidedPaymentId,
    string? VoidReason,
    DateTimeOffset RecordedAtUtc,
    string RecordedByActorId);

public interface ISubscriptionRepository
{
    Task<Subscription?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<SubscriptionBusinessId> NextBusinessIdAsync(CancellationToken ct);
    Task<bool> ExistsByBusinessIdAsync(SubscriptionBusinessId businessId, CancellationToken ct);
    Task<IReadOnlyList<Subscription>> ListAllAsync(SubscriptionStatus? status, CancellationToken ct);
    Task<SubscriptionDueSummaryDto?> GetDueSummaryByIdAsync(Guid id, DateOnly today, CancellationToken ct);
    Task<IReadOnlyList<SubscriptionDueSummaryDto>> ListDueSummariesAsync(
        Guid? serviceId,
        SubscriptionStatus? status,
        DateOnly today,
        CancellationToken ct);
    Task AddAsync(Subscription subscription, CancellationToken ct);
}

public interface IPaymentRepository
{
    Task<Payment?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<PaymentBusinessId> NextBusinessIdAsync(CancellationToken ct);
    Task<bool> ExistsByBusinessIdAsync(PaymentBusinessId businessId, CancellationToken ct);
    Task<bool> IsAlreadyVoidedAsync(Guid originalPaymentId, CancellationToken ct);
    Task<CursorPage<PaymentLedgerItemDto>> ListHistoryAsync(
        Guid? subscriptionId,
        PaymentStatus? entryStatus,
        string? cursor,
        int limit,
        CancellationToken ct);
    Task AddAsync(Payment payment, CancellationToken ct);
}
