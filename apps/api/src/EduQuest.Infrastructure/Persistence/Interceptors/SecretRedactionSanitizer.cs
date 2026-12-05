using System.Text.RegularExpressions;

namespace EduQuest.Infrastructure.Persistence.Interceptors;

internal static partial class SecretRedactionSanitizer
{
    public const string RedactedMarker = "[REDACTED]";

    [GeneratedRegex(
        "(?i)(\"([a-z0-9_.-]*(?:password|passphrase|secret|token|authorization|cookie|credential|private_?key|api_?key|client_?secret)[a-z0-9_.-]*)\"\\s*:\\s*)(\"[^\"\\\\]*(?:\\\\.[^\"\\\\]*)*\"|[^,}\\]]+)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex SensitiveJsonPairRegex();

    [GeneratedRegex(
        "^\"(dotenvx|vault|env)://[A-Z0-9_\\-/.]{3,128}\"$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex SafeVaultRefValueRegex();

    [GeneratedRegex(
        "(?i)(?:Bearer\\s+[A-Za-z0-9\\-_\\.]+|eyJ[A-Za-z0-9\\-_]+\\.[A-Za-z0-9\\-_]+\\.[A-Za-z0-9\\-_]+)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex RawJwtOrBearerRegex();

    public static string? Scrub(string? raw)
    {
        if (string.IsNullOrEmpty(raw)) return raw;

        var scrubbed = SensitiveJsonPairRegex().Replace(raw, static m =>
        {
            var key = m.Groups[2].Value;
            var val = m.Groups[3].Value.Trim();
            if (string.Equals(key, "CredentialVaultRef", StringComparison.OrdinalIgnoreCase) &&
                (string.Equals(val, "null", StringComparison.OrdinalIgnoreCase) || SafeVaultRefValueRegex().IsMatch(val)))
            {
                return m.Value;
            }
            return $"{m.Groups[1].Value}\"{RedactedMarker}\"";
        });

        return RawJwtOrBearerRegex().Replace(scrubbed, RedactedMarker);
    }
}
