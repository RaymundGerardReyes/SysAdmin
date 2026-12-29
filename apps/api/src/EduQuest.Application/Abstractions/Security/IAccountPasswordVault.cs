using EduQuest.Domain.Identity.Users;

namespace EduQuest.Application.Abstractions.Security;

/// <summary>
/// Stores service account passwords encrypted in the database. Writes join the caller's transaction.
/// </summary>
public interface IAccountPasswordVault
{
    /// <summary>Encrypts and stores the password; the returned reference identifies this exact version.</summary>
    Task<CredentialVaultReference> StoreAsync(Guid serviceAccountId, string password, CancellationToken ct);

    /// <summary>Decrypts the password, failing when the stored version is not the expected one.</summary>
    Task<string> ReadAsync(Guid serviceAccountId, CredentialVaultReference expectedVersion, CancellationToken ct);

    Task RemoveAsync(Guid serviceAccountId, CancellationToken ct);
}
