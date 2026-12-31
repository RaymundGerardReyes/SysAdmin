namespace EduQuest.Application.Features.Billing.PaymentsDue;

/// <param name="DaysUntilDue">Negative when the bill is late.</param>
/// <param name="NextAction">RecordPayment, SetNextDueDate, CompleteDetails or ReviewRequest.</param>
public sealed record PaymentDueItemDto(
    Guid SubscriptionId,
    string BusinessId,
    string ServiceName,
    string PlanName,
    decimal Amount,
    string CurrencyCode,
    DateOnly DueDate,
    int DaysUntilDue,
    bool IsPaid,
    string NextAction,
    string? RequestStatus,
    string? RequestReason);

public sealed record PaymentsDueTotalDto(string CurrencyCode, decimal Amount);

/// <param name="Totals">Unpaid bills only, one total per currency.</param>
public sealed record PaymentsDueDto(
    DateOnly AsOfDate,
    IReadOnlyList<PaymentDueItemDto> Items,
    IReadOnlyList<PaymentsDueTotalDto> Totals);
