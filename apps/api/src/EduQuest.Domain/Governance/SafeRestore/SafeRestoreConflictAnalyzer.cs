using System.Text.Json;
using EduQuest.Domain.Common;

namespace EduQuest.Domain.Governance.SafeRestore;

public enum FieldRestoreDiffStatus
{
    Unchanged = 0,
    WillRestore = 1,
    DriftedConflict = 2,
    MissingInTargetVersion = 3
}

public sealed record FieldRestoreDiffItem(
    string FieldName,
    string? TargetValueJson,
    string? CurrentLiveValueJson,
    string? ExpectedLiveValueJson,
    FieldRestoreDiffStatus Status);

public sealed record SafeRestoreConflictAnalysis(
    bool HasBlockingConflicts,
    IReadOnlyList<FieldRestoreDiffItem> FieldDiffs,
    IReadOnlyDictionary<string, string?> RestorableFieldValues);

public static class SafeRestoreConflictAnalyzer
{
    public static SafeRestoreConflictAnalysis Analyze(
        string targetVersionSnapshotJson,
        string currentLiveSnapshotJson,
        FieldRestoreMask? mask = null,
        string? expectedLiveSnapshotJson = null)
    {
        using var targetDoc = ParseObject(targetVersionSnapshotJson, "TARGET_SNAPSHOT_INVALID");
        using var liveDoc = ParseObject(currentLiveSnapshotJson, "LIVE_SNAPSHOT_INVALID");
        using var expectedDoc = string.IsNullOrWhiteSpace(expectedLiveSnapshotJson)
            ? null
            : ParseObject(expectedLiveSnapshotJson, "EXPECTED_SNAPSHOT_INVALID");

        var targetMap = ToCaseInsensitiveMap(targetDoc.RootElement);
        var liveMap = ToCaseInsensitiveMap(liveDoc.RootElement);
        var expectedMap = expectedDoc is null ? null : ToCaseInsensitiveMap(expectedDoc.RootElement);

        IEnumerable<string> fieldsToEvaluate = mask is not null
            ? mask.Fields
            : targetMap.Keys.Union(liveMap.Keys, StringComparer.OrdinalIgnoreCase);

        var diffs = new List<FieldRestoreDiffItem>();
        var restorableValues = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var hasBlockingConflicts = false;

        foreach (var field in fieldsToEvaluate.OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            var hasTarget = targetMap.TryGetValue(field, out var targetJson);
            liveMap.TryGetValue(field, out var liveJson);
            string? expectedJson = null;
            var hasExpected = expectedMap is not null && expectedMap.TryGetValue(field, out expectedJson);

            if (!hasTarget)
            {
                diffs.Add(new FieldRestoreDiffItem(
                    field, null, liveJson, expectedJson, FieldRestoreDiffStatus.MissingInTargetVersion));
                hasBlockingConflicts = true;
                continue;
            }

            // Drift check: if caller supplied a preview snapshot and live record changed since preview
            if (hasExpected && !string.Equals(expectedJson, liveJson, StringComparison.Ordinal))
            {
                diffs.Add(new FieldRestoreDiffItem(
                    field, targetJson, liveJson, expectedJson, FieldRestoreDiffStatus.DriftedConflict));
                hasBlockingConflicts = true;
                continue;
            }

            var isSame = string.Equals(targetJson, liveJson, StringComparison.Ordinal);
            diffs.Add(new FieldRestoreDiffItem(
                field,
                targetJson,
                liveJson,
                expectedJson,
                isSame ? FieldRestoreDiffStatus.Unchanged : FieldRestoreDiffStatus.WillRestore));

            if (!isSame)
            {
                restorableValues[field] = targetJson;
            }
        }

        return new SafeRestoreConflictAnalysis(hasBlockingConflicts, diffs, restorableValues);
    }

    private static JsonDocument ParseObject(string json, string errorCode)
    {
        try
        {
            var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                doc.Dispose();
                throw new DomainException(errorCode, "Record version snapshot must be a JSON object.");
            }

            return doc;
        }
        catch (JsonException)
        {
            throw new DomainException(errorCode, "Record version snapshot contains malformed JSON.");
        }
    }

    private static Dictionary<string, string?> ToCaseInsensitiveMap(JsonElement obj)
    {
        var map = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var prop in obj.EnumerateObject())
        {
            map[prop.Name] = prop.Value.ValueKind == JsonValueKind.Null ? null : prop.Value.GetRawText();
        }

        return map;
    }
}
