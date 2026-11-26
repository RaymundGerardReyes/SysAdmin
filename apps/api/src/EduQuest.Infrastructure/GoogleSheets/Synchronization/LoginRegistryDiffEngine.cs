using System.Security.Cryptography;
using System.Text;
using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Domain.Migration.Sync;

namespace EduQuest.Infrastructure.GoogleSheets.Synchronization;

public sealed record LoginRegistryDiffItem(
    LoginRegistrySheetEntry Entry,
    string RowContentHash,
    bool IsNewRow,
    bool HasChanged);

public static class LoginRegistryDiffEngine
{
    public static IReadOnlyList<LoginRegistryDiffItem> ComputeDiff(
        IReadOnlyList<LoginRegistrySheetEntry> observed,
        IReadOnlyDictionary<string, LoginRegistryShadowRow> existingByEmail)
    {
        var diffs = new List<LoginRegistryDiffItem>(observed.Count);
        foreach (var entry in observed)
        {
            var email = entry.Email.Trim().ToLowerInvariant();
            var hash = ComputeRowHash(entry.UserBusinessId, email, entry.DesiredEnabled);
            if (!existingByEmail.TryGetValue(email, out var shadow))
            {
                diffs.Add(new LoginRegistryDiffItem(entry, hash, IsNewRow: true, HasChanged: true));
            }
            else if (!string.Equals(shadow.RowContentHash, hash, StringComparison.Ordinal) ||
                     shadow.SheetDesiredEnabled != entry.DesiredEnabled)
            {
                diffs.Add(new LoginRegistryDiffItem(entry, hash, IsNewRow: false, HasChanged: true));
            }
            else
            {
                diffs.Add(new LoginRegistryDiffItem(entry, hash, IsNewRow: false, HasChanged: false));
            }
        }

        return diffs;
    }

    public static string ComputeRowHash(string userBusinessId, string normalizedEmail, bool desiredEnabled)
    {
        var raw = $"{userBusinessId.Trim().ToUpperInvariant()}|{normalizedEmail.Trim().ToLowerInvariant()}|{desiredEnabled}";
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(raw)))[..32];
    }
}
