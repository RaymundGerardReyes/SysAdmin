using EduQuest.Domain.Common;

namespace EduQuest.Domain.Access.Accounts;

public sealed record AccountIdentifier
{
    public string Value { get; }

    private AccountIdentifier(string value) => Value = value;

    public static AccountIdentifier Create(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new DomainException("ACCOUNT_IDENTIFIER_REQUIRED", "Service account identifier is required.");
        }

        var normalized = raw.Trim().ToLowerInvariant();
        if (normalized.Length > 256)
        {
            throw new DomainException("ACCOUNT_IDENTIFIER_TOO_LONG", "Service account identifier must be at most 256 characters.");
        }

        return new AccountIdentifier(normalized);
    }

    public override string ToString() => Value;
}
