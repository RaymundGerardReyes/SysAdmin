using EduQuest.Domain.Notifications.Deliveries;
using EduQuest.Domain.Notifications.Rules;

namespace EduQuest.Application.Abstractions.Persistence;

public sealed record NotificationItemDto(
    Guid Id,
    string DeduplicationKey,
    string? RuleCode,
    string TriggerType,
    string Severity,
    string RecipientScope,
    string Title,
    string Message,
    string SubjectEntityType,
    string SubjectEntityId,
    string ActionRoute,
    bool IsRead,
    DateTimeOffset? ReadAtUtc,
    DateTimeOffset OccurredAtUtc,
    long RowVersion);

public sealed record NotificationInboxPageDto(
    CursorPage<NotificationItemDto> Page,
    int UnreadCount);

public sealed record NotificationRuleDto(
    Guid Id,
    string Code,
    string Name,
    string TriggerType,
    int? LeadDays,
    string Severity,
    string TargetRoleOrScope,
    bool IsEnabled,
    string? Description,
    long RowVersion);

public interface INotificationRepository
{
    Task<Notification?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<bool> ExistsByDeduplicationKeyAsync(DeduplicationKey deduplicationKey, CancellationToken ct);
    Task<NotificationRule?> GetRuleByCodeAsync(string code, CancellationToken ct);
    Task<NotificationRule?> GetRuleByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<NotificationRule>> GetEnabledRulesByTriggerAsync(NotificationTriggerType triggerType, CancellationToken ct);
    Task<IReadOnlyList<NotificationRuleDto>> ListRulesAsync(CancellationToken ct);
    Task<NotificationInboxPageDto> ListUserInboxAsync(
        string actorId,
        IReadOnlyCollection<string> actorRoles,
        bool unreadOnly,
        string? cursor,
        int limit,
        CancellationToken ct);
    Task<int> MarkAllReadForActorAsync(
        string actorId,
        IReadOnlyCollection<string> recipientScopes,
        DateTimeOffset utcNow,
        CancellationToken ct);
    Task AddNotificationAsync(Notification notification, CancellationToken ct);
    Task AddRuleAsync(NotificationRule rule, CancellationToken ct);
}
