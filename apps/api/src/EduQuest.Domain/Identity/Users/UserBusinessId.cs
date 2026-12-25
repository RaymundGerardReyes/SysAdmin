using System.Text.RegularExpressions;
using EduQuest.Domain.Common;

namespace EduQuest.Domain.Identity.Users;

public sealed partial record UserBusinessId
{
    [GeneratedRegex("^USR-[A-Z0-9]{4,16}$", RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex Pattern();

    public string Value { get; }

    private UserBusinessId(string value) => Value = value;

    public static UserBusinessId Create(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new DomainException("USER_BUSINESS_ID_REQUIRED", "User business ID is required.");
        }

        var normalized = raw.Trim().ToUpperInvariant();
        if (!Pattern().IsMatch(normalized))
        {
            throw new DomainException(
                "USER_BUSINESS_ID_INVALID",
                "User business ID must follow the USR-<ALPHANUMERIC> format (e.g., USR-0001).");
        }

        return new UserBusinessId(normalized);
    }

    public static UserBusinessId FromSequence(long sequenceValue)
    {
        if (sequenceValue <= 0)
        {
            throw new DomainException("USER_SEQUENCE_INVALID", "User sequence value must be positive.");
        }

        return Create($"USR-{sequenceValue:D5}");
    }

    public override string ToString() => Value;
}
