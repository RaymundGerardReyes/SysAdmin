namespace EduQuest.Domain.Governance.SectionVisibility;

public static class HeadingSectionHierarchyPolicy
{
    /// <summary>
    /// Collapses redundant descendant selections when an ancestor heading is already selected.
    /// Example: ["billing", "billing/payments", "core/employees"] -> ["billing", "core/employees"].
    /// </summary>
    public static IReadOnlyList<SectionHierarchyPath> NormalizeMultiSelection(
        IEnumerable<SectionHierarchyPath> selectedPaths)
    {
        var ordered = selectedPaths
            .Distinct()
            .OrderBy(p => p.Depth)
            .ThenBy(p => p.Value, StringComparer.Ordinal)
            .ToArray();

        var normalized = new List<SectionHierarchyPath>();
        foreach (var candidate in ordered)
        {
            if (normalized.Any(accepted => accepted.IsStrictAncestorOf(candidate)))
            {
                continue;
            }

            normalized.Add(candidate);
        }

        return normalized;
    }

    public static bool IsCoveredByHiddenPaths(
        SectionHierarchyPath path,
        IReadOnlySet<string> hiddenPaths)
    {
        if (hiddenPaths.Contains(path.Value))
        {
            return true;
        }

        return path.EnumerateStrictAncestors().Any(a => hiddenPaths.Contains(a.Value));
    }
}
