namespace EduQuest.Infrastructure.Observability;

/// <summary>
/// Masks ~70% of characters inside emails, resource IDs, and OAuth client identifiers
/// before writing structured diagnostic logs so runtime output stays safe to share.
/// </summary>
public static class SensitiveLogMasker
{
    public static string MaskEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return "(none)";
        var trimmed = email.Trim();
        var at = trimmed.IndexOf('@');
        if (at <= 0 || at == trimmed.Length - 1) return MaskToken(trimmed);

        var local = trimmed[..at];
        var domain = trimmed[(at + 1)..];
        var dot = domain.LastIndexOf('.');
        var domainHost = dot > 0 ? domain[..dot] : domain;
        var domainTld = dot > 0 ? domain[dot..] : string.Empty;

        return $"{MaskSegment(local)}@{MaskSegment(domainHost)}{domainTld}";
    }

    public static string MaskToken(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "(none)";
        var trimmed = value.Trim();
        var slash = trimmed.IndexOf('/');
        if (slash > 0 && slash < trimmed.Length - 1)
        {
            return $"{trimmed[..(slash + 1)]}{MaskSegment(trimmed[(slash + 1)..])}";
        }

        return MaskSegment(trimmed);
    }

    public static string MaskClientId(string? clientId)
    {
        if (string.IsNullOrWhiteSpace(clientId)) return "(none)";
        var trimmed = clientId.Trim();
        var dash = trimmed.IndexOf('-');
        if (dash > 0 && dash < trimmed.Length - 1)
        {
            return $"{MaskSegment(trimmed[..dash])}-{MaskSegment(trimmed[(dash + 1)..])}";
        }

        return MaskSegment(trimmed);
    }

    private static string MaskSegment(string segment)
    {
        var len = segment.Length;
        if (len <= 2) return new string('*', len);
        if (len <= 5) return $"{segment[0]}{new string('*', len - 2)}{segment[^1]}";

        // Mask ~70% of characters, keeping ~15% head and ~15% tail.
        var maskCount = Math.Max(1, (int)Math.Ceiling(len * 0.70));
        var visible = Math.Max(2, len - maskCount);
        var head = Math.Max(1, (visible + 1) / 2);
        var tail = Math.Max(1, visible - head);
        if (head + tail >= len)
        {
            head = 1;
            tail = 1;
        }

        return $"{segment[..head]}***{segment[^tail..]}";
    }
}
