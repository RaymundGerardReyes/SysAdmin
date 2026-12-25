using System.Security.Cryptography;
using System.Text;
using EduQuest.Domain.Migration.Contracts;

namespace EduQuest.Infrastructure.GoogleSheets.Contracts;

public static class SchemaFingerprintCalculator
{
    public static SchemaFingerprint Compute(IEnumerable<string> headers)
    {
        var canonical = string.Join('|', headers.Select(h => (h ?? string.Empty).Trim().ToLowerInvariant()));
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)))[..32];
        return SchemaFingerprint.Create(hash);
    }
}
