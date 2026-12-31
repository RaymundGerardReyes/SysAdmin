using EduQuest.Domain.Billing.PurchaseRequests;
using EduQuest.Domain.Billing.Subscriptions;

namespace EduQuest.Application.Abstractions.Persistence;

/// <summary>An active subscription with a verified due date and what is known about that bill.</summary>
public sealed record BillSnapshot(
    Subscription Subscription,
    string ServiceName,
    PurchaseRequestProfile? Profile,
    bool IsPaid,
    PurchaseRequest? Request,
    DateOnly? PreviousRequestDueDate);

/// <param name="RuleReminderDays">Null when there is no "subscription due soon" rule.</param>
public sealed record PaymentsDueSource(IReadOnlyList<BillSnapshot> Bills, int? RuleReminderDays);

public interface IPaymentsDueReader
{
    Task<PaymentsDueSource> ReadAsync(CancellationToken ct);
}
