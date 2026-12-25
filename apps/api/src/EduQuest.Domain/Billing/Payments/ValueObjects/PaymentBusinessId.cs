using System.Text.RegularExpressions;
using EduQuest.Domain.Common;

namespace EduQuest.Domain.Billing.Payments;

public sealed partial record PaymentBusinessId
{
    [GeneratedRegex("^PAY-[A-Z0-9]{4,16}$", RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();

    public string Value { get; }

    private PaymentBusinessId(string value) => Value = value;

    public static PaymentBusinessId Create(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new DomainException("PAYMENT_BUSINESS_ID_REQUIRED", "Payment business ID is required.");
        }

        var normalized = raw.Trim().ToUpperInvariant();
        if (!Pattern().IsMatch(normalized))
        {
            throw new DomainException(
                "PAYMENT_BUSINESS_ID_INVALID",
                "Payment business ID must follow the PAY-<ALPHANUMERIC> format (e.g., PAY-202611).");
        }

        return new PaymentBusinessId(normalized);
    }

    public static PaymentBusinessId FromSequence(long sequenceValue)
    {
        if (sequenceValue <= 0)
        {
            throw new DomainException("PAYMENT_SEQUENCE_INVALID", "Payment sequence value must be positive.");
        }

        return Create($"PAY-{sequenceValue:D5}");
    }

    public override string ToString() => Value;
}
