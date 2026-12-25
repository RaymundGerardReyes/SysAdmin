using EduQuest.Domain.Common;

namespace EduQuest.Domain.Billing.Payments;

public sealed class PositivePaymentAmountRule(decimal amount) : IBusinessRule
{
    public string Code => "PAYMENT_AMOUNT_NOT_POSITIVE";

    public string Message => "Payment transaction amount must be strictly greater than zero.";

    public bool IsBroken() => amount <= 0m;
}
