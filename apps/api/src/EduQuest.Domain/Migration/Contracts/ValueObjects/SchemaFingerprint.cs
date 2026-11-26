using EduQuest.Domain.Common;

namespace EduQuest.Domain.Migration.Contracts;

public sealed record SchemaFingerprint
{
    public string Value { get; }

    private SchemaFingerprint(string value) => Value = value;

    public static SchemaFingerprint Create(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new DomainException("SCHEMA_FINGERPRINT_REQUIRED", "Schema fingerprint hash cannot be empty.");
        }

        var normalized = raw.Trim().ToLowerInvariant();
        if (normalized.Length < 8 || normalized.Length > 128)
        {
            throw new DomainException("SCHEMA_FINGERPRINT_INVALID", "Schema fingerprint must be between 8 and 128 characters.");
        }

        return new SchemaFingerprint(normalized);
    }

    public override string ToString() => Value;
}
