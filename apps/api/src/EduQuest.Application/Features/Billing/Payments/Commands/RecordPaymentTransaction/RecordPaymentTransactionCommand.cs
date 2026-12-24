using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Domain.Billing.Payments;

namespace EduQuest.Application.Features.Billing.Payments.Commands.RecordPaymentTransaction;

public sealed record RecordPaymentTransactionCommand(
    string? BusinessId,
    Guid SubscriptionId,
    decimal Amount,
    string CurrencyCode,
    DateOnly PeriodStartDate,
    DateOnly PeriodEndDate,
    DateOnly PaidOnDate,
    string PaymentMethod,
    string? ReferenceNumber,
    string IdempotencyKey)
    : IControlledCommand<PaymentRecordedDto>
{
    public string CommandName => "Billing.RecordPaymentTransaction";
    public string? TargetEntityType => nameof(Payment);
}

public sealed record PaymentRecordedDto(
    Guid Id,
    string BusinessId,
    Guid SubscriptionId,
    decimal Amount,
    string CurrencyCode,
    DateOnly PaidOnDate,
    string EntryStatus,
    long RowVersion);
