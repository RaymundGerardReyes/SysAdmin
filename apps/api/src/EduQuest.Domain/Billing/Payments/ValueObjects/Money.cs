using EduQuest.Domain.Common;

namespace EduQuest.Domain.Billing.Payments;

public sealed record Money
{
    public decimal Amount { get; init; }
    public string CurrencyCode { get; init; }

    private Money(decimal amount, string currencyCode)
    {
        Amount = decimal.Round(amount, 4, MidpointRounding.AwayFromZero);
        CurrencyCode = currencyCode;
    }

    private Money()
    {
        CurrencyCode = "PHP";
    }

    public static Money CreatePositive(decimal amount, string currencyCode)
    {
        var normalizedCurrency = ValidateCurrency(currencyCode);

        var rule = new PositivePaymentAmountRule(amount);
        if (rule.IsBroken())
        {
            throw new DomainException(rule.Code, rule.Message);
        }

        return new Money(amount, normalizedCurrency);
    }

    public static Money CreateCompensatingVoid(Money original) =>
        new(-Math.Abs(original.Amount), original.CurrencyCode);

    internal static Money Rehydrate(decimal amount, string currencyCode) =>
        new(amount, ValidateCurrency(currencyCode));

    private static string ValidateCurrency(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || raw.Trim().Length != 3 || !raw.Trim().All(char.IsLetter))
        {
            throw new DomainException("CURRENCY_CODE_INVALID", "Currency code must be a 3-letter ISO-4217 code.");
        }

        return raw.Trim().ToUpperInvariant();
    }
}
