using EduQuest.Domain.Common;

namespace EduQuest.Domain.Governance.SectionVisibility;

/// <summary>
/// Prevents orphaned visible child sections by blocking restoration of any heading whose
/// ancestor heading is still hidden.
/// </summary>
public sealed class ParentHierarchyValidOnRestoreRule(
    SectionHierarchyPath targetPath,
    IReadOnlySet<string> currentlyHiddenPaths)
    : IBusinessRule
{
    public string Code => "PARENT_SECTION_STILL_HIDDEN";

    public string Message =>
        $"Cannot restore section '{targetPath.Value}' while one or more parent headings remain hidden. Restore parent sections first.";

    public bool IsBroken() =>
        targetPath.EnumerateStrictAncestors()
            .Any(ancestor => currentlyHiddenPaths.Contains(ancestor.Value));
}
