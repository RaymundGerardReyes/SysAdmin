using System.Text.RegularExpressions;

namespace EduQuest.Infrastructure.Persistence.Interceptors;

internal static partial class SecretRedactionSanitizer
{
    public const string RedactedMarker = "[REDACTED]";

    [GeneratedRegex(
        "(?i)(\"(?:[a-z0-9_.-]*(?:password|passphrase|secret|token|authorization|cookie|credential|private_?key|api_?key|client_?secret)[a-z0-9_.-]*)\"\\s*:\\s*)(?:\"[^\"\\\\]*(?:\\\\.[^\"\\\\]*)*\"|[^,}\\]]+)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex SensitiveJsonPairRegex();

    [GeneratedRegex(
        "(?i)(?:Bearer\\s+[A-Za-z0-9\\-_\\.]+|eyJ[A-Za-z0-9\\-_]+\\.[A-Za-z0-9\\-_]+\\.[A-Za-z0-9\\-_]+)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex RawJwtOrBearerRegex();

    public static string? Scrub(string? raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return raw;
        }

        var scrubbed = SensitiveJsonPairRegex().Replace(raw, $"$1\"{RedactedMarker}\"");
        return RawJwtOrBearerRegex().Replace(scrubbed, RedactedMarker);
    }
}
