using System.Text.RegularExpressions;
using EduQuest.Domain.Common;

namespace EduQuest.Domain.Access.Services;

public sealed partial record ServiceBusinessId
{
    [GeneratedRegex("^SVC-[A-Z0-9]{4,16}$", RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();

    public string Value { get; }

    private ServiceBusinessId(string value) => Value = value;

    public static ServiceBusinessId Create(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new DomainException("SERVICE_BUSINESS_ID_REQUIRED", "Service business ID is required.");
        }

        var normalized = raw.Trim().ToUpperInvariant();
        if (!Pattern().IsMatch(normalized))
        {
            throw new DomainException(
                "SERVICE_BUSINESS_ID_INVALID",
                "Service business ID must follow the SVC-<ALPHANUMERIC> format (e.g., SVC-GW01).");
        }

        return new ServiceBusinessId(normalized);
    }

    public static ServiceBusinessId FromSequence(long sequenceValue)
    {
        if (sequenceValue <= 0)
        {
            throw new DomainException("SERVICE_SEQUENCE_INVALID", "Service sequence value must be positive.");
        }

        return Create($"SVC-{sequenceValue:D5}");
    }

    public override string ToString() => Value;
}
