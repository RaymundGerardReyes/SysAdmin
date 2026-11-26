using EduQuest.Domain.Common;
using EduQuest.Domain.Notifications.Deliveries;

namespace EduQuest.Domain.Notifications.Rules;

public sealed class NotificationRule : AggregateRoot<Guid>
{
    private NotificationRule(
        Guid id,
        string code,
        string name,
        NotificationTriggerType triggerType,
        int? leadDays,
        NotificationSeverity severity,
        string targetRoleOrScope,
        bool isEnabled,
        string? description)
        : base(id)
    {
        Code = code;
        Name = name;
        TriggerType = triggerType;
        LeadDays = leadDays;
        Severity = severity;
        TargetRoleOrScope = targetRoleOrScope;
        IsEnabled = isEnabled;
        Description = description;
    }

    private NotificationRule()
    {
        Code = string.Empty;
        Name = string.Empty;
        TargetRoleOrScope = "*";
    }

    public string Code { get; private set; }
    public string Name { get; private set; }
    public NotificationTriggerType TriggerType { get; private set; }
    public int? LeadDays { get; private set; }
    public NotificationSeverity Severity { get; private set; }
    public string TargetRoleOrScope { get; private set; }
    public bool IsEnabled { get; private set; }
    public string? Description { get; private set; }

    public static NotificationRule Create(
        string code,
        string name,
        NotificationTriggerType triggerType,
        int? leadDays,
        NotificationSeverity severity,
        string targetRoleOrScope,
        bool isEnabled = true,
        string? description = null)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("NOTIFICATION_RULE_CODE_REQUIRED", "Notification rule code is required.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("NOTIFICATION_RULE_NAME_REQUIRED", "Notification rule name is required.");
        }

        if (leadDays.HasValue && (leadDays.Value < 0 || leadDays.Value > 365))
        {
            throw new DomainException("NOTIFICATION_RULE_LEAD_DAYS_INVALID", "Lead days must be between 0 and 365.");
        }

        return new NotificationRule(
            Guid.CreateVersion7(),
            code.Trim().ToUpperInvariant(),
            name.Trim(),
            triggerType,
            leadDays,
            severity,
            string.IsNullOrWhiteSpace(targetRoleOrScope) ? "*" : targetRoleOrScope.Trim(),
            isEnabled,
            string.IsNullOrWhiteSpace(description) ? null : description.Trim());
    }

    public void UpdateRule(
        string name,
        int? leadDays,
        NotificationSeverity severity,
        string targetRoleOrScope,
        bool isEnabled,
        string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("NOTIFICATION_RULE_NAME_REQUIRED", "Notification rule name is required.");
        }

        if (leadDays.HasValue && (leadDays.Value < 0 || leadDays.Value > 365))
        {
            throw new DomainException("NOTIFICATION_RULE_LEAD_DAYS_INVALID", "Lead days must be between 0 and 365.");
        }

        Name = name.Trim();
        LeadDays = leadDays;
        Severity = severity;
        TargetRoleOrScope = string.IsNullOrWhiteSpace(targetRoleOrScope) ? "*" : targetRoleOrScope.Trim();
        IsEnabled = isEnabled;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }
}
