using System.Globalization;
using System.Text;

namespace EduQuest.Infrastructure.Persistence.Repositories;

/// <summary>
/// URL-safe Base64 keyset cursor codec. Uses LastIndexOf('|') on decode so display names
/// containing '|' never corrupt or reset keyset pagination.
/// </summary>
public static class KeysetCursorCodec
{
    public static string EncodeStringKey(string sortKey, Guid id) =>
        EncodeRaw($"{sortKey}|{id:N}");

    public static bool TryDecodeStringKey(string? cursor, out string sortKey, out Guid id)
    {
        sortKey = string.Empty;
        id = default;

        if (!TryDecodeRaw(cursor, out var decoded))
        {
            return false;
        }

        var sepIndex = decoded.LastIndexOf('|');
        if (sepIndex < 0 || sepIndex + 1 >= decoded.Length)
        {
            return false;
        }

        if (!Guid.TryParse(decoded[(sepIndex + 1)..], out id))
        {
            return false;
        }

        sortKey = decoded[..sepIndex];
        return true;
    }

    public static string EncodeDateKey(DateOnly dateKey, Guid id) =>
        EncodeRaw($"{dateKey:yyyy-MM-dd}|{id:N}");

    public static bool TryDecodeDateKey(string? cursor, out DateOnly dateKey, out Guid id)
    {
        dateKey = default;
        id = default;

        if (!TryDecodeStringKey(cursor, out var rawDate, out id))
        {
            return false;
        }

        return DateOnly.TryParseExact(
            rawDate,
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out dateKey);
    }

    private static string EncodeRaw(string payload) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(payload))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

    private static bool TryDecodeRaw(string? cursor, out string decoded)
    {
        decoded = string.Empty;
        if (string.IsNullOrWhiteSpace(cursor))
        {
            return false;
        }

        try
        {
            var padded = cursor.Replace('-', '+').Replace('_', '/');
            padded = (padded.Length % 4) switch
            {
                2 => padded + "==",
                3 => padded + "=",
                _ => padded
            };

            decoded = Encoding.UTF8.GetString(Convert.FromBase64String(padded));
            return true;
        }
        catch
        {
            return false;
        }
    }
}
