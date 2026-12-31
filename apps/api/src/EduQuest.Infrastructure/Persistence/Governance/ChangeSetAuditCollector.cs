using System.Text.Json;
using EduQuest.Domain.Common;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Governance;

internal sealed record CapturedFieldDiff(string FieldName, string? OldValueJson, string? NewValueJson);

internal sealed record CapturedEntityMutation(
    string EntityType,
    string EntityId,
    EntityState OriginalState,
    long PostSaveRowVersion,
    string SnapshotJson,
    IReadOnlyList<CapturedFieldDiff> FieldDiffs);

public sealed class ChangeSetAuditCollector
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly List<CapturedEntityMutation> _mutations = [];

    internal void CapturePendingChanges(EduQuestDbContext dbContext)
    {
        foreach (var entry in dbContext.ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
            {
                continue;
            }

            var schema = entry.Metadata.GetSchema();
            var table = entry.Metadata.GetTableName();

            // Skip outbox/idempotency, append-only audit/version rows, and encrypted token/password tables.
            if (string.Equals(schema, "outbox", StringComparison.OrdinalIgnoreCase) ||
                table is "audit_events" or "audit_changes" or "record_versions" or "google_chat_connections" or "service_account_passwords"
                    or "zoho_bigin_connections" or "zoho_bigin_parent_cache" or "zoho_bigin_activity_snapshots" or "zoho_bigin_audit_events")
            {
                continue;
            }

            var entityType = entry.Metadata.ClrType.Name;
            var pkValue = entry.Properties
                .FirstOrDefault(p => p.Metadata.IsPrimaryKey())
                ?.CurrentValue?.ToString() ?? string.Empty;

            var diffs = new List<CapturedFieldDiff>();
            var snapshotMap = new Dictionary<string, object?>(StringComparer.Ordinal);

            foreach (var prop in entry.Properties)
            {
                var propName = prop.Metadata.Name;
                var currentVal = prop.CurrentValue;
                snapshotMap[propName] = NormalizeForJson(currentVal);

                if (entry.State == EntityState.Added)
                {
                    diffs.Add(new CapturedFieldDiff(
                        propName,
                        OldValueJson: null,
                        NewValueJson: SerializeNullable(currentVal)));
                }
                else if (entry.State == EntityState.Modified && prop.IsModified)
                {
                    var oldJson = SerializeNullable(prop.OriginalValue);
                    var newJson = SerializeNullable(currentVal);
                    if (!string.Equals(oldJson, newJson, StringComparison.Ordinal))
                    {
                        diffs.Add(new CapturedFieldDiff(propName, oldJson, newJson));
                    }
                }
                else if (entry.State == EntityState.Deleted)
                {
                    diffs.Add(new CapturedFieldDiff(
                        propName,
                        OldValueJson: SerializeNullable(prop.OriginalValue),
                        NewValueJson: null));
                }
            }

            foreach (var complex in entry.ComplexProperties)
            {
                foreach (var nestedProp in complex.Properties)
                {
                    var nestedName = $"{complex.Metadata.Name}.{nestedProp.Metadata.Name}";
                    var currentVal = nestedProp.CurrentValue;
                    snapshotMap[nestedName] = NormalizeForJson(currentVal);

                    if (entry.State == EntityState.Added)
                    {
                        diffs.Add(new CapturedFieldDiff(nestedName, null, SerializeNullable(currentVal)));
                    }
                    else if (entry.State == EntityState.Modified && nestedProp.IsModified)
                    {
                        var oldJson = SerializeNullable(nestedProp.OriginalValue);
                        var newJson = SerializeNullable(currentVal);
                        if (!string.Equals(oldJson, newJson, StringComparison.Ordinal))
                        {
                            diffs.Add(new CapturedFieldDiff(nestedName, oldJson, newJson));
                        }
                    }
                }
            }

            long postSaveRowVersion = 1;
            if (entry.Entity is IOptimisticConcurrency concurrent)
            {
                postSaveRowVersion = concurrent.RowVersion;
                snapshotMap["RowVersion"] = postSaveRowVersion;
            }

            _mutations.Add(new CapturedEntityMutation(
                EntityType: entityType,
                EntityId: pkValue,
                OriginalState: entry.State,
                PostSaveRowVersion: postSaveRowVersion,
                SnapshotJson: JsonSerializer.Serialize(snapshotMap, JsonOptions),
                FieldDiffs: diffs));
        }
    }

    internal IReadOnlyList<CapturedEntityMutation> Drain()
    {
        var copy = _mutations.ToArray();
        _mutations.Clear();
        return copy;
    }

    internal void Clear() => _mutations.Clear();

    private static object? NormalizeForJson(object? value) => value switch
    {
        null => null,
        string or bool or int or long or decimal or double or float or Guid or DateTimeOffset or DateTime => value,
        Enum e => e.ToString(),
        _ => value.ToString()
    };

    private static string? SerializeNullable(object? value) =>
        value is null ? null : JsonSerializer.Serialize(NormalizeForJson(value), JsonOptions);
}
