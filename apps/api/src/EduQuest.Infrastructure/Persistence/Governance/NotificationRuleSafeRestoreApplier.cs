using System.Text.Json;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Notifications.Deliveries;
using EduQuest.Domain.Notifications.Rules;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Governance;

public sealed class NotificationRuleSafeRestoreApplier(EduQuestDbContext dbContext) : ISafeRestoreTargetApplier
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly HashSet<string> Supported = new(StringComparer.OrdinalIgnoreCase) { nameof(NotificationRule.Name), nameof(NotificationRule.LeadDays), nameof(NotificationRule.Severity), nameof(NotificationRule.TargetRoleOrScope), nameof(NotificationRule.IsEnabled), nameof(NotificationRule.Description) };
    public string EntityType => nameof(NotificationRule);

    public async Task<LiveRecordSnapshot?> GetLiveSnapshotAsync(string entityId, CancellationToken ct)
    {
        if (!Guid.TryParse(entityId, out var id)) return null;
        var rule = await dbContext.NotificationRules.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, ct);
        if (rule is null) return null;

        var map = new Dictionary<string, object?>
        {
            ["Id"] = rule.Id,
            ["Code"] = rule.Code,
            ["Name"] = rule.Name,
            ["LeadDays"] = rule.LeadDays,
            ["Severity"] = rule.Severity.ToString(),
            ["TargetRoleOrScope"] = rule.TargetRoleOrScope,
            ["IsEnabled"] = rule.IsEnabled,
            ["Description"] = rule.Description,
            ["RowVersion"] = rule.RowVersion
        };

        return new LiveRecordSnapshot(EntityType, rule.Id.ToString(), rule.RowVersion, JsonSerializer.Serialize(map, JsonOptions));
    }

    public async Task<bool> ApplyRestoredFieldsAsync(
        string entityId,
        long expectedRowVersion,
        IReadOnlyDictionary<string, string?> fieldValuesJson,
        CancellationToken ct)
    {
        if (!Guid.TryParse(entityId, out var id) || !SafeRestoreFieldGuard.AllSupported(fieldValuesJson, Supported)) return false;
        var rule = await dbContext.NotificationRules.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (rule is null) return false;

        dbContext.Entry(rule).Property(r => r.RowVersion).OriginalValue = expectedRowVersion;

        var name = fieldValuesJson.TryGetValue(nameof(NotificationRule.Name), out var nameJson) && !string.IsNullOrWhiteSpace(nameJson)
            ? JsonSerializer.Deserialize<string>(nameJson, JsonOptions) ?? rule.Name
            : rule.Name;
        var leadDays = fieldValuesJson.TryGetValue(nameof(NotificationRule.LeadDays), out var leadJson)
            ? (string.IsNullOrWhiteSpace(leadJson) ? null : JsonSerializer.Deserialize<int?>(leadJson, JsonOptions))
            : rule.LeadDays;
        var severity = rule.Severity;
        if (fieldValuesJson.TryGetValue(nameof(NotificationRule.Severity), out var sevJson) && !string.IsNullOrWhiteSpace(sevJson))
        {
            var parsed = JsonSerializer.Deserialize<string>(sevJson, JsonOptions);
            if (Enum.TryParse<NotificationSeverity>(parsed, ignoreCase: true, out var sevVal))
                severity = sevVal;
        }
        var targetScope = fieldValuesJson.TryGetValue(nameof(NotificationRule.TargetRoleOrScope), out var scopeJson) && !string.IsNullOrWhiteSpace(scopeJson)
            ? JsonSerializer.Deserialize<string>(scopeJson, JsonOptions) ?? rule.TargetRoleOrScope
            : rule.TargetRoleOrScope;
        var isEnabled = fieldValuesJson.TryGetValue(nameof(NotificationRule.IsEnabled), out var enJson) && !string.IsNullOrWhiteSpace(enJson)
            ? JsonSerializer.Deserialize<bool>(enJson, JsonOptions)
            : rule.IsEnabled;
        var description = fieldValuesJson.TryGetValue(nameof(NotificationRule.Description), out var descJson)
            ? (string.IsNullOrWhiteSpace(descJson) ? null : JsonSerializer.Deserialize<string>(descJson, JsonOptions))
            : rule.Description;

        rule.UpdateRule(name, leadDays, severity, targetScope, isEnabled, description);
        return true;
    }
}
