using EduQuest.Domain.Common;

namespace EduQuest.Domain.Integrations.GoogleChat;

public sealed record ProtectedTokenBlob
{
    public byte[] Ciphertext { get; }
    public byte[] Nonce { get; }
    public byte[] Tag { get; }
    public int KeyVersion { get; }

    private ProtectedTokenBlob(byte[] ciphertext, byte[] nonce, byte[] tag, int keyVersion)
    {
        Ciphertext = ciphertext;
        Nonce = nonce;
        Tag = tag;
        KeyVersion = keyVersion;
    }

    public static ProtectedTokenBlob Create(byte[] ciphertext, byte[] nonce, byte[] tag, int keyVersion)
    {
        if (ciphertext is null || ciphertext.Length == 0)
            throw new DomainException("GCHAT_TOKEN_CIPHERTEXT_REQUIRED", "Encrypted token ciphertext is required.");
        if (nonce is null || nonce.Length != 12)
            throw new DomainException("GCHAT_TOKEN_NONCE_INVALID", "AES-GCM nonce must be exactly 12 bytes.");
        if (tag is null || tag.Length != 16)
            throw new DomainException("GCHAT_TOKEN_TAG_INVALID", "AES-GCM authentication tag must be exactly 16 bytes.");
        if (keyVersion <= 0)
            throw new DomainException("GCHAT_KEY_VERSION_INVALID", "Key version must be positive.");

        return new ProtectedTokenBlob([.. ciphertext], [.. nonce], [.. tag], keyVersion);
    }
}
