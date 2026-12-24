using FluentValidation;

namespace EduQuest.Application.Features.Billing.Payments.Commands.RecordPaymentTransaction;

public sealed class RecordPaymentTransactionValidator : AbstractValidator<RecordPaymentTransactionCommand>
{
    public RecordPaymentTransactionValidator()
    {
        RuleFor(x => x.BusinessId).MaximumLength(32).When(x => !string.IsNullOrWhiteSpace(x.BusinessId));
        RuleFor(x => x.SubscriptionId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0m);
        RuleFor(x => x.CurrencyCode).NotEmpty().Length(3);
        RuleFor(x => x.PeriodEndDate).GreaterThanOrEqualTo(x => x.PeriodStartDate);
        RuleFor(x => x.PaymentMethod).NotEmpty().MaximumLength(80);
        RuleFor(x => x.ReferenceNumber).MaximumLength(128);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}
