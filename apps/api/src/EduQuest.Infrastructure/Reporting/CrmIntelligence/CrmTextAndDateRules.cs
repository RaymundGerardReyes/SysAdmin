using System.Globalization;
using System.Text;

namespace EduQuest.Infrastructure.Reporting.CrmIntelligence;

internal static class CrmTextAndDateRules
{
    private static readonly char[] WordSeparators =
        ['-', '_', '/', '\\', '.', ',', ':', ';', '(', ')', '[', ']', '{', '}', '|'];

    private static readonly string[] DateTimeFormats =
    [
        "yyyy-MM-dd",
        "yyyy-M-d",
        "yyyy-MM-dd HH:mm:ss",
        "yyyy-MM-dd HH:mm",
        "yyyy-M-d H:mm:ss",
        "yyyy-M-d H:mm",
        "yyyy-MM-dd hh:mm:ss tt",
        "yyyy-MM-dd hh:mm tt",
        "yyyy-MM-dd h:mm:ss tt",
        "yyyy-MM-dd h:mm tt",
        "MM/dd/yyyy",
        "M/d/yyyy",
        "MM/dd/yyyy HH:mm:ss",
        "MM/dd/yyyy HH:mm",
        "M/d/yyyy H:mm:ss",
        "M/d/yyyy H:mm",
        "MM/dd/yyyy hh:mm:ss tt",
        "MM/dd/yyyy hh:mm tt",
        "M/d/yyyy h:mm:ss tt",
        "M/d/yyyy h:mm tt",
        "dd MMM yyyy",
        "d MMM yyyy"
    ];

    public static string CanonicalHeader(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        return CollapseWhitespace(raw.Replace('\uFEFF', ' ').Replace('\u00A0', ' ')).ToLowerInvariant();
    }

    public static string NormalizePersonName(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        return CollapseWhitespace(raw.Replace('\t', ' ').Replace('\u00A0', ' '));
    }

    public static HashSet<string> BuildExcludedSet(
        IEnumerable<string>? configured,
        IEnumerable<string>? callerOverrides)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (configured is not null)
        {
            foreach (var name in configured)
            {
                var norm = NormalizePersonName(name);
                if (norm.Length > 0) set.Add(norm);
            }
        }

        if (callerOverrides is not null)
        {
            foreach (var name in callerOverrides)
            {
                var norm = NormalizePersonName(name);
                if (norm.Length > 0) set.Add(norm);
            }
        }

        return set;
    }

    public static bool HasStandaloneWord(string? sourceText, string wantedWord)
    {
        if (string.IsNullOrWhiteSpace(sourceText) || string.IsNullOrWhiteSpace(wantedWord))
            return false;

        var sb = new StringBuilder(sourceText.Length + 2);
        sb.Append(' ');
        foreach (var ch in sourceText)
        {
            if (ch == '\t' || ch == '\u00A0' || Array.IndexOf(WordSeparators, ch) >= 0)
                sb.Append(' ');
            else
                sb.Append(char.ToLowerInvariant(ch));
        }
        sb.Append(' ');

        var normalized = " " + CollapseWhitespace(sb.ToString()) + " ";
        var needle = " " + wantedWord.Trim().ToLowerInvariant() + " ";
        return normalized.Contains(needle, StringComparison.Ordinal);
    }

    public static bool HasPhrase(string? sourceText, string phrase) =>
        !string.IsNullOrWhiteSpace(sourceText) &&
        CollapseWhitespace(sourceText).Contains(phrase, StringComparison.OrdinalIgnoreCase);

    public static bool TryParseDateOnly(string? raw, out DateOnly date)
    {
        date = default;
        if (!TryParseDateTime(raw, out var dt)) return false;
        date = DateOnly.FromDateTime(dt);
        return true;
    }

    public static bool TryParseDateTime(string? raw, out DateTime value)
    {
        value = default;
        if (string.IsNullOrWhiteSpace(raw)) return false;

        var cleaned = CollapseWhitespace(raw.Replace('\t', ' ').Replace('T', ' '));
        if (cleaned.EndsWith("AM", StringComparison.OrdinalIgnoreCase) ||
            cleaned.EndsWith("PM", StringComparison.OrdinalIgnoreCase))
        {
            var suffix = cleaned[^2..].ToUpperInvariant();
            var prefix = cleaned[..^2].TrimEnd();
            cleaned = $"{prefix} {suffix}";
        }

        if (double.TryParse(cleaned, NumberStyles.Float, CultureInfo.InvariantCulture, out var oa)
            && oa is >= 20000d and < 2958465d)
        {
            value = DateTime.FromOADate(oa);
            return true;
        }

        if (DateTime.TryParseExact(
            cleaned,
            DateTimeFormats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AllowWhiteSpaces,
            out value))
        {
            return value.Year is >= 1900 and <= 9998;
        }

        if (cleaned.Length >= 10 && DateOnly.TryParseExact(
            cleaned[..10],
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var isoDate))
        {
            value = isoDate.ToDateTime(TimeOnly.MinValue);
            return true;
        }

        return false;
    }

    public static string BuildTargetStageLabel(DateOnly activityStart, DateOnly activityEnd)
    {
        var selectedDays = activityEnd.DayNumber - activityStart.DayNumber + 1;
        if (selectedDays <= 0) return "SELECTED PERIOD INVALID";

        var policyStart = new DateOnly(2026, 10, 12);
        var initialStageEnd = new DateOnly(2026, 11, 10);
        var fullStageStart = new DateOnly(2026, 11, 11);

        if (activityEnd < policyStart)
            return $"BEFORE POLICY START | SELECTED PERIOD: {selectedDays} DAY(S)";

        if (activityStart >= policyStart && activityEnd <= initialStageEnd)
            return $"INITIAL 30-DAY STAGE | POLICY REFERENCE: 70% OF 24 PER 7 DAYS = 16.8 (~17) | SELECTED PERIOD: {selectedDays} DAY(S)";

        if (activityStart >= fullStageStart)
            return $"FULL-TARGET STAGE | POLICY REFERENCE: 24 PER 7 DAYS | SELECTED PERIOD: {selectedDays} DAY(S)";

        return $"MIXED POLICY STAGE | 16.8 (~17) THROUGH 10 NOV 2026, THEN 24 PER 7 DAYS | SELECTED PERIOD: {selectedDays} DAY(S)";
    }

    public static string GuardFormula(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        return value[0] is '=' or '+' or '-' or '@' ? $"'{value}" : value;
    }

    public static string CollapseWhitespace(string input)
    {
        var sb = new StringBuilder(input.Length);
        var prevSpace = false;
        foreach (var ch in input.Trim())
        {
            if (char.IsWhiteSpace(ch))
            {
                if (!prevSpace) sb.Append(' ');
                prevSpace = true;
            }
            else
            {
                sb.Append(ch);
                prevSpace = false;
            }
        }
        return sb.ToString();
    }
}
