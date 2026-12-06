using System.Security.Cryptography;
using System.Text;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Identity.Users;
using EduQuest.Domain.Integrations.GoogleChat;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.GoogleChat;

/// <summary>
/// Encrypts per-user Google Chat OAuth tokens with AES-256-GCM bound to ApplicationUserId AAD.
/// </summary>
public sealed class AesGcmGoogleChatTokenProtector(
    ISecretVaultResolver secretVaultResolver,
    IOptions<GoogleChatInboxOptions> options)
    : IGoogleChatTokenProtector
{
    private readonly GoogleChatInboxOptions _options = options.Value;

    public async Task<ProtectedTokenBlob> ProtectAsync(
        Guid applicationUserId,
        string tokenKind,
        string plaintext,
        CancellationToken ct)
    {
        if (applicationUserId == Guid.Empty)
            throw new ArgumentException("ApplicationUserId is required.", nameof(applicationUserId));
        if (string.IsNullOrEmpty(plaintext))
            throw new ArgumentException("Token plaintext cannot be empty.", nameof(plaintext));

        var key = await ResolveKeyBytesAsync(ct);
        var plaintextBytes = Encoding.UTF8.GetBytes(plaintext);
        var nonce = new byte[12];
        RandomNumberGenerator.Fill(nonce);
        var ciphertext = new byte[plaintextBytes.Length];
        var tag = new byte[16];
        var aad = BuildAad(applicationUserId, tokenKind, _options.KeyVersion);

        try
        {
            using var aes = new AesGcm(key, 16);
            aes.Encrypt(nonce, plaintextBytes, ciphertext, tag, aad);
            return ProtectedTokenBlob.Create(ciphertext, nonce, tag, _options.KeyVersion);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
            CryptographicOperations.ZeroMemory(plaintextBytes);
        }
    }

    public async Task<string> UnprotectAsync(
        Guid applicationUserId,
        string tokenKind,
        ProtectedTokenBlob blob,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(blob);
        if (applicationUserId == Guid.Empty)
            throw new ArgumentException("ApplicationUserId is required.", nameof(applicationUserId));

        var key = await ResolveKeyBytesAsync(ct);
        var plaintextBytes = new byte[blob.Ciphertext.Length];
        var aad = BuildAad(applicationUserId, tokenKind, blob.KeyVersion);

        try
        {
            using var aes = new AesGcm(key, 16);
            aes.Decrypt(blob.Nonce, blob.Ciphertext, blob.Tag, plaintextBytes, aad);
            return Encoding.UTF8.GetString(plaintextBytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
            CryptographicOperations.ZeroMemory(plaintextBytes);
        }
    }

    private async Task<byte[]> ResolveKeyBytesAsync(CancellationToken ct)
    {
        var raw = await secretVaultResolver.ResolveSecretAsync(
            CredentialVaultReference.Create(_options.EncryptionKeyVaultRef),
            ct);

        byte[] keyBytes;
        try
        {
            keyBytes = Convert.FromBase64String(raw.Trim());
        }
        catch (FormatException ex)
        {
            throw new InvalidOperationException(
                "Google Chat token encryption key must be a valid 32-byte Base64 string.", ex);
        }

        if (keyBytes.Length != 32)
        {
            CryptographicOperations.ZeroMemory(keyBytes);
            throw new InvalidOperationException(
                "Google Chat token encryption key must decode to exactly 32 bytes (AES-256).");
        }

        return keyBytes;
    }

    private static byte[] BuildAad(Guid applicationUserId, string tokenKind, int keyVersion) =>
        Encoding.UTF8.GetBytes($"eduquest:gchat:v{keyVersion}:{applicationUserId:D}:{tokenKind.Trim().ToLowerInvariant()}");
}
