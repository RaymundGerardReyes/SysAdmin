using System.Reflection;

namespace EduQuest.Api.Extensions;

public sealed record BuildVersionInfo(
    string Version,
    string CommitSha,
    string InformationalVersion)
{
    public static BuildVersionInfo Current { get; } = LoadFromEntryAssembly();

    private static BuildVersionInfo LoadFromEntryAssembly()
    {
        var assembly = typeof(BuildVersionInfo).Assembly;
        var rawInformational = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion
            ?.Trim();

        if (string.IsNullOrWhiteSpace(rawInformational))
        {
            var fallback = assembly.GetName().Version?.ToString(3) ?? "0.0.0";
            return new BuildVersionInfo(fallback, "local", fallback);
        }

        var plusIndex = rawInformational.IndexOf('+', StringComparison.Ordinal);
        if (plusIndex < 0)
        {
            return new BuildVersionInfo(rawInformational, "local", rawInformational);
        }

        var semVer = rawInformational[..plusIndex];
        var metadata = rawInformational[(plusIndex + 1)..].Trim();

        // Normalize optional "sha." prefix and present a concise 7-char short SHA for logs/probes.
        var normalizedMeta = metadata.StartsWith("sha.", StringComparison.OrdinalIgnoreCase)
            ? metadata[4..]
            : metadata;

        var commitSha = normalizedMeta.Length switch
        {
            0 => "local",
            > 7 when IsHex(normalizedMeta) => normalizedMeta[..7].ToLowerInvariant(),
            _ => normalizedMeta
        };

        return new BuildVersionInfo(semVer, commitSha, rawInformational);
    }

    private static bool IsHex(string value)
    {
        foreach (var ch in value)
        {
            if (!Uri.IsHexDigit(ch))
            {
                return false;
            }
        }

        return true;
    }
}
