using EduQuest.Domain.Common;

namespace EduQuest.Domain.Notifications.Deliveries;

public sealed record DeduplicationKey
{
    public string Value { get; }

    private DeduplicationKey(string value) => Value = value;

    public static DeduplicationKey Create(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new DomainException("NOTIFICATION_DEDUP_KEY_REQUIRED", "Notification deduplication key is required.");
        }

        var normalized = raw.Trim().ToLowerInvariant();
        if (normalized.Length > 192)
        {
            normalized = normalized[..192];
        }

        return new DeduplicationKey(normalized);
    }

    public override string ToString() => Value;
}
