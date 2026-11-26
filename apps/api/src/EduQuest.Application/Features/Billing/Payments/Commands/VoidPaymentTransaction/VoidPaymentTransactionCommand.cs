using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Domain.Billing.Payments;
using FluentValidation;

namespace EduQuest.Application.Features.Billing.Payments.Commands.VoidPaymentTransaction;

public sealed record VoidPaymentTransactionCommand(
    Guid OriginalPaymentId,
    string VoidBusinessId,
    string AuditReason,
    string IdempotencyKey)
    : IControlledCommand<PaymentVoidedDto>
{
    public string CommandName => "Billing.VoidPaymentTransaction";
    public string? TargetEntityType => nameof(Payment);
    public string? TargetEntityId => OriginalPaymentId.ToString();
}

public sealed record PaymentVoidedDto(
    Guid VoidEntryId,
    string VoidBusinessId,
    Guid OriginalPaymentId,
    decimal OffsettingAmount,
    string CurrencyCode,
    string EntryStatus);

public sealed class VoidPaymentTransactionValidator : AbstractValidator<VoidPaymentTransactionCommand>
{
    public VoidPaymentTransactionValidator()
    {
        RuleFor(x => x.OriginalPaymentId).NotEmpty();
        RuleFor(x => x.VoidBusinessId).NotEmpty().MaximumLength(32);
        RuleFor(x => x.AuditReason).NotEmpty().MinimumLength(5).MaximumLength(500);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}
