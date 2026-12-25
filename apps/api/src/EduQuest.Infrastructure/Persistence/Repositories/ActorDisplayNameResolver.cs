using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories;

internal static class ActorDisplayNameResolver
{
    public static async Task<IReadOnlyDictionary<string, string>> ResolveAsync(
        EduQuestDbContext dbContext,
        IEnumerable<string> actorIds,
        CancellationToken ct)
    {
        var distinct = actorIds
            .Where(a => !string.IsNullOrWhiteSpace(a))
            .Select(a => a.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (distinct.Length == 0)
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        var lowerSet = distinct.Select(a => a.ToLowerInvariant()).ToArray();
        var guidSet = distinct
            .Select(a => Guid.TryParse(a, out var g) ? (Guid?)g : null)
            .Where(g => g.HasValue)
            .Select(g => g!.Value)
            .ToArray();

        var users = await dbContext.ApplicationUsers
            .AsNoTracking()
            .Where(u => lowerSet.Contains(u.NormalizedEmail) || guidSet.Contains(u.Id))
            .Select(u => new { u.Id, u.NormalizedEmail, BusinessId = u.BusinessId.Value, u.DisplayName })
            .ToListAsync(ct);

        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var u in users)
        {
            map[u.NormalizedEmail] = u.DisplayName;
            map[u.Id.ToString()] = u.DisplayName;
            map[u.BusinessId] = u.DisplayName;
        }

        return map;
    }

    public static string Lookup(IReadOnlyDictionary<string, string> map, string? actorId)
    {
        if (string.IsNullOrWhiteSpace(actorId)) return "System";
        var key = actorId.Trim();
        return map.TryGetValue(key, out var displayName) && !string.IsNullOrWhiteSpace(displayName)
            ? displayName
            : key;
    }
}
