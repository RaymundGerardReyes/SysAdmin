using System.Security.Cryptography;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Identity.Users;
using EduQuest.Infrastructure.GoogleChat;
using Microsoft.Extensions.Options;
using Xunit;

namespace EduQuest.Architecture.Tests;

public sealed class GoogleChatTokenProtectorTests
{
    private sealed class StubSecretVaultResolver(string secret) : ISecretVaultResolver
    {
        public Task<string> ResolveSecretAsync(CredentialVaultReference vaultReference, CancellationToken ct) =>
            Task.FromResult(secret);
    }

    [Fact]
    public async Task ProtectAndUnprotect_RoundTripsPlaintext_AndRejectsCrossUserAadTamper()
    {
        var keyBytes = new byte[32];
        RandomNumberGenerator.Fill(keyBytes);
        var keyBase64 = Convert.ToBase64String(keyBytes);

        var options = Options.Create(new GoogleChatInboxOptions
        {
            Enabled = true,
            KeyVersion = 1,
            EncryptionKeyVaultRef = "dotenvx://GOOGLE_CHAT_TOKEN_ENCRYPTION_KEY"
        });

        var protector = new AesGcmGoogleChatTokenProtector(new StubSecretVaultResolver(keyBase64), options);
        var userA = Guid.CreateVersion7();
        var userB = Guid.CreateVersion7();
        const string plaintext = "ya29.test-google-chat-access-token";

        var blob = await protector.ProtectAsync(userA, "access", plaintext, CancellationToken.None);
        var decrypted = await protector.UnprotectAsync(userA, "access", blob, CancellationToken.None);

        Assert.Equal(plaintext, decrypted);
        await Assert.ThrowsAnyAsync<CryptographicException>(() =>
            protector.UnprotectAsync(userB, "access", blob, CancellationToken.None));
        await Assert.ThrowsAnyAsync<CryptographicException>(() =>
            protector.UnprotectAsync(userA, "refresh", blob, CancellationToken.None));
    }
}
