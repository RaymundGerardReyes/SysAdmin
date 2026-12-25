using System.Text.RegularExpressions;
using EduQuest.Domain.Common;

namespace EduQuest.Domain.Governance.SectionVisibility;

/// <summary>
/// Canonical hierarchical heading path (e.g., "billing", "billing/subscriptions", "billing/subscriptions/due-monitor").
/// </summary>
public sealed partial record SectionHierarchyPath
{
    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*(?:/[a-z0-9]+(?:-[a-z0-9]+)*)*$", RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex PathPattern();

    public string Value { get; }
    public IReadOnlyList<string> Segments { get; }
    public int Depth => Segments.Count;

    public SectionHierarchyPath? ParentPath =>
        Depth <= 1 ? null : new SectionHierarchyPath(string.Join('/', Segments.Take(Depth - 1)));

    private SectionHierarchyPath(string normalized)
    {
        Value = normalized;
        Segments = normalized.Split('/');
    }

    public static SectionHierarchyPath Create(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new DomainException("SECTION_PATH_REQUIRED", "Section hierarchy path is required.");
        }

        var normalized = raw.Trim().Trim('/').ToLowerInvariant();
        if (normalized.Length > 256 || !PathPattern().IsMatch(normalized))
        {
            throw new DomainException(
                "SECTION_PATH_INVALID",
                "Section path must contain lowercase alphanumeric kebab-case segments separated by '/'.");
        }

        return new SectionHierarchyPath(normalized);
    }

    public bool IsStrictAncestorOf(SectionHierarchyPath candidate) =>
        candidate.Depth > Depth &&
        candidate.Value.StartsWith($"{Value}/", StringComparison.Ordinal);

    public IEnumerable<SectionHierarchyPath> EnumerateStrictAncestors()
    {
        for (var i = 1; i < Segments.Count; i++)
        {
            yield return new SectionHierarchyPath(string.Join('/', Segments.Take(i)));
        }
    }

    public bool Equals(SectionHierarchyPath? other) => other is not null && string.Equals(Value, other.Value, StringComparison.Ordinal);

    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);

    public override string ToString() => Value;
}
