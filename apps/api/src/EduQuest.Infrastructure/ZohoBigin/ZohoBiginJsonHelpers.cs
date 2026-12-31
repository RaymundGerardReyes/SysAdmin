using System.Globalization;
using System.Text.Json;
using EduQuest.Domain.Reporting.CrmDistribution;

namespace EduQuest.Infrastructure.ZohoBigin;

public static class ZohoBiginJsonHelpers
{
    public static string? Str(JsonElement el, string prop)
    {
        if (el.ValueKind != JsonValueKind.Object || !el.TryGetProperty(prop, out var val)) return null;
        return val.ValueKind switch
        {
            JsonValueKind.String => val.GetString()?.Trim(),
            JsonValueKind.Number => val.GetRawText(),
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            _ => null
        };
    }

    public static (string? Id, string? Name, string? Email) Lookup(JsonElement el, string prop)
    {
        if (el.ValueKind != JsonValueKind.Object || !el.TryGetProperty(prop, out var val)) return (null, null, null);
        if (val.ValueKind == JsonValueKind.String) return (null, val.GetString()?.Trim(), null);
        if (val.ValueKind != JsonValueKind.Object) return (null, null, null);
        return (Str(val, "id"), Str(val, "name") ?? Str(val, "full_name"), Str(val, "email"));
    }

    public static DateTimeOffset? ParseTimestamp(JsonElement el, string prop)
    {
        var raw = Str(el, prop);
        if (string.IsNullOrWhiteSpace(raw)) return null;
        return DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dto)
            ? dto.ToUniversalTime()
            : null;
    }

    public static DateOnly? ParseDateOnly(JsonElement el, string prop)
    {
        var raw = Str(el, prop);
        if (string.IsNullOrWhiteSpace(raw)) return null;
        if (raw.Length >= 10 && DateOnly.TryParseExact(raw[..10], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
            return d;
        return DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dto)
            ? DateOnly.FromDateTime(dto.DateTime)
            : null;
    }

    public static string? FlattenTags(JsonElement el)
    {
        if (!el.TryGetProperty("Tag", out var tagEl) || tagEl.ValueKind != JsonValueKind.Array) return null;
        var names = new List<string>();
        foreach (var t in tagEl.EnumerateArray())
        {
            var n = t.ValueKind == JsonValueKind.Object ? Str(t, "name") : t.ValueKind == JsonValueKind.String ? t.GetString() : null;
            if (!string.IsNullOrWhiteSpace(n)) names.Add(n.Trim());
        }
        return names.Count > 0 ? string.Join(", ", names) : null;
    }

    public static string? FlattenComplex(JsonElement el, string prop)
    {
        if (!el.TryGetProperty(prop, out var val) || val.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            return null;
        return val.ValueKind switch
        {
            JsonValueKind.String => val.GetString()?.Trim(),
            JsonValueKind.Object => Str(val, "ALARM") ?? Str(val, "RRULE") ?? val.GetRawText(),
            JsonValueKind.Array => val.GetArrayLength() == 0 ? null : val.GetRawText(),
            _ => val.GetRawText()
        };
    }

    public static string NormalizeRelatedModule(string? rawModule)
    {
        if (string.IsNullOrWhiteSpace(rawModule)) return string.Empty;
        return rawModule.Trim().ToLowerInvariant() switch
        {
            "deal" or "deals" or "pipeline" or "pipelines" => "Pipelines",
            "company" or "companies" or "account" or "accounts" => "Accounts",
            "contact" or "contacts" => "Contacts",
            "product" or "products" => "Products",
            _ => rawModule.Trim()
        };
    }

    public static string FormatLocalAuditTime(DateTimeOffset utcStamp, string orgTimeZone)
    {
        var tz = CrmScheduleTimeCalculator.ResolveTimeZone(orgTimeZone);
        var local = TimeZoneInfo.ConvertTime(utcStamp.ToUniversalTime(), tz);
        return local.DateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    }
}
