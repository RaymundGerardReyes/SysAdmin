using EduQuest.Application.Abstractions.Reporting;

namespace EduQuest.Infrastructure.Reporting.CrmIntelligence;

/// <summary>
/// Evaluates positive IncludedActors allowlists, explicit ExcludedActors lists,
/// and per-actor Purpose tags while preserving the full discovered roster for interactive toggling.
/// </summary>
internal static class CrmActorFilterHelper
{
    public static HashSet<string>? BuildIncludedSet(IReadOnlyList<string>? includedActors)
    {
        if (includedActors is null || includedActors.Count == 0) return null;
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in includedActors)
        {
            var norm = CrmTextAndDateRules.NormalizePersonName(raw);
            if (norm.Length > 0) set.Add(norm);
        }
        return set.Count > 0 ? set : null;
    }

    public static bool IsExcluded(string normName, HashSet<string> excluded, HashSet<string>? includedAllowlist)
    {
        if (normName.Length == 0) return false;
        if (excluded.Contains(normName)) return true;
        if (includedAllowlist is not null && !includedAllowlist.Contains(normName)) return true;
        return false;
    }

    public static IReadOnlyList<CrmDiscoveredActorDto> BuildDiscoveredRoster(
        Dictionary<string, int> metricCountsByActor,
        HashSet<string> excluded,
        HashSet<string>? includedAllowlist,
        IReadOnlyDictionary<string, string>? purposes,
        string defaultIncludedPurpose)
    {
        var purposeLookup = purposes is null
            ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, string>(purposes, StringComparer.OrdinalIgnoreCase);

        return metricCountsByActor
            .OrderBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase)
            .Select(kv =>
            {
                var isIncluded = !IsExcluded(kv.Key, excluded, includedAllowlist);
                var purpose = purposeLookup.TryGetValue(kv.Key, out var custom) && !string.IsNullOrWhiteSpace(custom)
                    ? custom.Trim()
                    : isIncluded
                        ? defaultIncludedPurpose
                        : excluded.Contains(kv.Key)
                            ? "Excluded: Configured / Manual"
                            : "Excluded: Filtered Out";

                return new CrmDiscoveredActorDto(
                    CrmName: kv.Key,
                    IsIncluded: isIncluded,
                    PurposeTag: purpose,
                    MatchedEmployeeId: null,
                    EmployeeBusinessId: null,
                    MatchedWorkEmail: null,
                    DepartmentName: null,
                    HasGoogleChatIdentity: false,
                    MetricCount: kv.Value);
            })
            .ToArray();
    }
}
