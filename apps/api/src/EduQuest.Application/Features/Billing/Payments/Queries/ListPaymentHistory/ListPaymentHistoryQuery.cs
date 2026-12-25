using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Billing.Payments;
using FluentValidation;

namespace EduQuest.Application.Features.Billing.Payments.Queries.ListPaymentHistory;

public sealed record ListPaymentHistoryQuery(
    Guid? SubscriptionId = null,
    PaymentStatus? EntryStatus = null,
    string? Cursor = null,
    int Limit = 25)
    : IQuery<CursorPage<PaymentLedgerItemDto>>
{
    public string QueryName => "Billing.ListPaymentHistory";
    public string? TargetEntityType => nameof(Payment);
    public string? TargetEntityId => SubscriptionId?.ToString();
}

public sealed class ListPaymentHistoryValidator : AbstractValidator<ListPaymentHistoryQuery>
{
    public ListPaymentHistoryValidator() => RuleFor(x => x.Limit).InclusiveBetween(1, 100);
}
