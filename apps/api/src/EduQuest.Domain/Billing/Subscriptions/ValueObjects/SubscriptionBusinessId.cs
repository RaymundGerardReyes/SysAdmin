using System.Text.RegularExpressions;
using EduQuest.Domain.Common;

namespace EduQuest.Domain.Billing.Subscriptions;

public sealed partial record SubscriptionBusinessId
{
    [GeneratedRegex("^SUB-[A-Z0-9]{4,16}$", RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();

    public string Value { get; }

    private SubscriptionBusinessId(string value) => Value = value;

    public static SubscriptionBusinessId Create(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new DomainException("SUBSCRIPTION_BUSINESS_ID_REQUIRED", "Subscription business ID is required.");
        }

        var normalized = raw.Trim().ToUpperInvariant();
        if (!Pattern().IsMatch(normalized))
        {
            throw new DomainException(
                "SUBSCRIPTION_BUSINESS_ID_INVALID",
                "Subscription business ID must follow the SUB-<ALPHANUMERIC> format (e.g., SUB-GW01).");
        }

        return new SubscriptionBusinessId(normalized);
    }

    public static SubscriptionBusinessId FromSequence(long sequenceValue)
    {
        if (sequenceValue <= 0)
        {
            throw new DomainException("SUBSCRIPTION_SEQUENCE_INVALID", "Subscription sequence value must be positive.");
        }

        return Create($"SUB-{sequenceValue:D5}");
    }

    public override string ToString() => Value;
}
