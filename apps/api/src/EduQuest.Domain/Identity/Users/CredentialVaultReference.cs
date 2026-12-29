using System.Text.RegularExpressions;
using EduQuest.Domain.Common;

namespace EduQuest.Domain.Identity.Users;

/// <summary>
/// Stores a non-secret vault pointer (e.g., "dotenvx://IDENTITY_SIGNING_KEY") — never raw secret material.
/// </summary>
public sealed partial record CredentialVaultReference
{
    [GeneratedRegex("^(dotenvx|vault|env)://[A-Z0-9_\\-/.]{3,128}$", RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex ReferencePattern();

    private const string StoredPasswordPrefix = "vault://DATABASE/";

    public string ReferenceUri { get; }

    /// <summary>True when the secret is an encrypted password stored in the EduQuest database.</summary>
    public bool IsStoredPassword => ReferenceUri.StartsWith(StoredPasswordPrefix, StringComparison.Ordinal);

    /// <summary>Server-generated reference to one version of a service account's stored password.</summary>
    public static CredentialVaultReference ForStoredPassword(Guid serviceAccountId, Guid passwordVersion) =>
        Create(StoredPasswordPrefix + $"{serviceAccountId:N}/{passwordVersion:N}".ToUpperInvariant());

    private CredentialVaultReference(string referenceUri) => ReferenceUri = referenceUri;

    public static CredentialVaultReference Create(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            throw new DomainException("VAULT_REF_REQUIRED", "Credential vault reference URI cannot be empty.");
        }

        var trimmed = raw.Trim();
        if (!ReferencePattern().IsMatch(trimmed))
        {
            throw new DomainException(
                "VAULT_REF_INVALID",
                "Credential vault reference must use a valid scheme (dotenvx://, vault://, or env://) and never contain raw secrets.");
        }

        return new CredentialVaultReference(trimmed);
    }

    public override string ToString() => ReferenceUri;
}
