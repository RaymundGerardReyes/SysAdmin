using System.Security.Cryptography;
using System.Text;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.Users;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.Security;

public sealed class AccountPasswordVaultOptions
{
    public const string SectionName = "Security:AccountPasswords";

    /// <summary>Where the 32-byte Base64 key is read from. The key never lives beside the data it protects.</summary>
    public string EncryptionKeyVaultRef { get; set; } = "dotenvx://SERVICE_ACCOUNT_PASSWORD_KEY";
    public int KeyVersion { get; set; } = 1;
}

/// <summary>
/// AES-256-GCM encrypted passwords in access.service_account_passwords. Each ciphertext is bound to its
/// account and version, so a row copied onto another account cannot be decrypted.
/// </summary>
public sealed class DatabaseAccountPasswordVault(
    EduQuestDbContext dbContext,
    ISecretVaultResolver secretVaultResolver,
    IOptions<AccountPasswordVaultOptions> options,
    TimeProvider timeProvider)
    : IAccountPasswordVault
{
    public async Task<CredentialVaultReference> StoreAsync(Guid serviceAccountId, string password, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);

        var keyVersion = options.Value.KeyVersion;
        var passwordVersion = Guid.CreateVersion7();
        var key = await ResolveKeyAsync(ct);
        var plaintext = Encoding.UTF8.GetBytes(password);
        var nonce = RandomNumberGenerator.GetBytes(12);
        var ciphertext = new byte[plaintext.Length];
        var tag = new byte[16];

        try
        {
            using var aes = new AesGcm(key, tag.Length);
            aes.Encrypt(nonce, plaintext, ciphertext, tag, BuildAad(serviceAccountId, passwordVersion, keyVersion));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
            CryptographicOperations.ZeroMemory(plaintext);
        }

        var stored = await dbContext.ServiceAccountPasswords.FindAsync([serviceAccountId], ct);
        if (stored is null)
        {
            stored = ServiceAccountPassword.Create(serviceAccountId);
            dbContext.ServiceAccountPasswords.Add(stored);
        }

        stored.Replace(passwordVersion, ciphertext, nonce, tag, keyVersion, timeProvider.GetUtcNow());
        return CredentialVaultReference.ForStoredPassword(serviceAccountId, passwordVersion);
    }

    public async Task<string> ReadAsync(
        Guid serviceAccountId,
        CredentialVaultReference expectedVersion,
        CancellationToken ct)
    {
        var stored = await dbContext.ServiceAccountPasswords.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == serviceAccountId, ct);
        if (stored is null ||
            expectedVersion != CredentialVaultReference.ForStoredPassword(serviceAccountId, stored.PasswordVersion))
        {
            throw new InvalidOperationException("The requested password version is not stored for this account.");
        }

        var key = await ResolveKeyAsync(ct);
        var plaintext = new byte[stored.Ciphertext.Length];
        try
        {
            using var aes = new AesGcm(key, stored.Tag.Length);
            aes.Decrypt(
                stored.Nonce, stored.Ciphertext, stored.Tag, plaintext,
                BuildAad(serviceAccountId, stored.PasswordVersion, stored.KeyVersion));
            return Encoding.UTF8.GetString(plaintext);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }

    public async Task RemoveAsync(Guid serviceAccountId, CancellationToken ct)
    {
        var stored = await dbContext.ServiceAccountPasswords.FindAsync([serviceAccountId], ct);
        if (stored is not null)
        {
            dbContext.ServiceAccountPasswords.Remove(stored);
        }
    }

    private async Task<byte[]> ResolveKeyAsync(CancellationToken ct)
    {
        try
        {
            var raw = await secretVaultResolver.ResolveSecretAsync(
                CredentialVaultReference.Create(options.Value.EncryptionKeyVaultRef), ct);
            var key = Convert.FromBase64String(raw.Trim());
            if (key.Length == 32)
            {
                return key;
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or FormatException)
        {
            // Reported below without echoing configuration details.
        }

        throw new DomainException(
            "ACCOUNT_PASSWORD_KEY_MISSING",
            "Passwords cannot be saved or opened because the server has no valid password encryption key. Contact your administrator.");
    }

    private static byte[] BuildAad(Guid serviceAccountId, Guid passwordVersion, int keyVersion) =>
        Encoding.UTF8.GetBytes($"eduquest:service-account-password:v{keyVersion}:{serviceAccountId:D}:{passwordVersion:D}");
}
