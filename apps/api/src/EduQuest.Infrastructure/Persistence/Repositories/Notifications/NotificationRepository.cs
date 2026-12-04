using System.Text;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Notifications.Deliveries;
using EduQuest.Domain.Notifications.Rules;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Notifications;

public sealed class NotificationRepository(EduQuestDbContext dbContext) : INotificationRepository
{
    public Task<Notification?> GetByIdAsync(Guid id, CancellationToken ct) =>
        dbContext.Notifications.Include(n => n.Deliveries).FirstOrDefaultAsync(n => n.Id == id, ct);

    public Task<bool> ExistsByDeduplicationKeyAsync(DeduplicationKey deduplicationKey, CancellationToken ct) =>
        dbContext.Notifications.AsNoTracking().AnyAsync(n => n.DeduplicationKey == deduplicationKey, ct);

    public Task<NotificationRule?> GetRuleByCodeAsync(string code, CancellationToken ct) =>
        dbContext.NotificationRules.FirstOrDefaultAsync(r => r.Code == code, ct);

    public Task<NotificationRule?> GetRuleByIdAsync(Guid id, CancellationToken ct) =>
        dbContext.NotificationRules.FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<IReadOnlyList<NotificationRule>> GetEnabledRulesByTriggerAsync(
        NotificationTriggerType triggerType,
        CancellationToken ct) =>
        await dbContext.NotificationRules.AsNoTracking()
            .Where(r => r.TriggerType == triggerType && r.IsEnabled)
            .OrderBy(r => r.Code)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<NotificationRuleDto>> ListRulesAsync(CancellationToken ct) =>
        await dbContext.NotificationRules.AsNoTracking()
            .OrderBy(r => r.TriggerType)
            .ThenBy(r => r.Code)
            .Select(r => new NotificationRuleDto(
                r.Id,
                r.Code,
                r.Name,
                r.TriggerType.ToString(),
                r.LeadDays,
                r.Severity.ToString(),
                r.TargetRoleOrScope,
                r.IsEnabled,
                r.Description,
                r.RowVersion))
            .ToListAsync(ct);

    public async Task<NotificationInboxPageDto> ListUserInboxAsync(
        string actorId,
        IReadOnlyCollection<string> actorRoles,
        bool unreadOnly,
        string? cursor,
        int limit,
        CancellationToken ct)
    {
        var scopes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "*", actorId };
        foreach (var r in actorRoles)
        {
            if (!string.IsNullOrWhiteSpace(r))
                scopes.Add(r.Trim());
        }

        var lowerScopes = scopes
            .Select(s => s.ToLowerInvariant())
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var baseQuery = dbContext.Notifications.AsNoTracking()
            .Where(n => !n.IsDismissed && (lowerScopes.Contains(n.RecipientScope.ToLower()) || n.RecipientScope == "*"));

        var unreadCount = await baseQuery.CountAsync(n => !n.IsRead, ct);

        var pageQuery = unreadOnly ? baseQuery.Where(n => !n.IsRead) : baseQuery;
        if (TryDecodeCursor(cursor, out var cursorTime, out var cursorId))
        {
            pageQuery = pageQuery.Where(n =>
                n.OccurredAtUtc < cursorTime ||
                (n.OccurredAtUtc == cursorTime && n.Id.CompareTo(cursorId) < 0));
        }

        var rows = await pageQuery
            .OrderByDescending(n => n.OccurredAtUtc)
            .ThenByDescending(n => n.Id)
            .Select(n => new NotificationItemDto(
                n.Id,
                n.DeduplicationKey.Value,
                n.RuleCode,
                n.TriggerType.ToString(),
                n.Severity.ToString(),
                n.RecipientScope,
                n.Title,
                n.Message,
                n.SubjectEntityType,
                n.SubjectEntityId,
                n.ActionRoute,
                n.IsRead,
                n.ReadAtUtc,
                n.OccurredAtUtc,
                n.RowVersion))
            .Take(limit + 1)
            .ToListAsync(ct);

        var hasMore = rows.Count > limit;
        var items = hasMore ? rows.Take(limit).ToArray() : rows.ToArray();
        var nextCursor = hasMore && items.Length > 0
            ? EncodeCursor(items[^1].OccurredAtUtc, items[^1].Id)
            : null;

        return new NotificationInboxPageDto(new CursorPage<NotificationItemDto>(items, nextCursor, hasMore), unreadCount);
    }

    public Task<int> MarkAllReadForActorAsync(
        string actorId,
        IReadOnlyCollection<string> recipientScopes,
        DateTimeOffset utcNow,
        CancellationToken ct)
    {
        var cleanActor = string.IsNullOrWhiteSpace(actorId) ? "unknown" : actorId.Trim();
        var lowerScopes = recipientScopes
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim().ToLowerInvariant())
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        return dbContext.Notifications
            .Where(n => !n.IsDismissed && !n.IsRead && (lowerScopes.Contains(n.RecipientScope.ToLower()) || n.RecipientScope == "*"))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(n => n.IsRead, true)
                    .SetProperty(n => n.ReadAtUtc, utcNow)
                    .SetProperty(n => n.ReadByActorId, cleanActor)
                    .SetProperty(n => n.UpdatedAtUtc, utcNow)
                    .SetProperty(n => n.UpdatedByActorId, cleanActor)
                    .SetProperty(n => n.RowVersion, n => n.RowVersion + 1),
                ct);
    }

    public Task AddNotificationAsync(Notification notification, CancellationToken ct) =>
        dbContext.Notifications.AddAsync(notification, ct).AsTask();

    public Task AddRuleAsync(NotificationRule rule, CancellationToken ct) =>
        dbContext.NotificationRules.AddAsync(rule, ct).AsTask();

    private static string EncodeCursor(DateTimeOffset occurredAt, Guid id) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes($"{occurredAt.UtcTicks}|{id:N}"))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static bool TryDecodeCursor(string? cursor, out DateTimeOffset occurredAt, out Guid id)
    {
        occurredAt = default;
        id = default;
        if (string.IsNullOrWhiteSpace(cursor)) return false;

        try
        {
            var padded = cursor.Replace('-', '+').Replace('_', '/');
            padded = (padded.Length % 4) switch { 2 => padded + "==", 3 => padded + "=", _ => padded };
            var parts = Encoding.UTF8.GetString(Convert.FromBase64String(padded)).Split('|');
            if (parts.Length == 2 && long.TryParse(parts[0], out var ticks) && Guid.TryParse(parts[1], out id))
            {
                occurredAt = new DateTimeOffset(ticks, TimeSpan.Zero);
                return true;
            }
        }
        catch
        {
        }

        return false;
    }
}
