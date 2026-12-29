using EduQuest.Domain.Common;

namespace EduQuest.Domain.Access.Accounts;

/// <summary>
/// The encrypted password of one <see cref="ServiceAccount"/> (Id is the service account ID).
/// Holds ciphertext only and is excluded from audit capture and safe restore.
/// </summary>
public sealed class ServiceAccountPassword : EntityBase<Guid>
{
    private ServiceAccountPassword(Guid serviceAccountId)
        : base(serviceAccountId)
    {
    }

    private ServiceAccountPassword()
    {
    }

    public Guid PasswordVersion { get; private set; }
    public byte[] Ciphertext { get; private set; } = [];
    public byte[] Nonce { get; private set; } = [];
    public byte[] Tag { get; private set; } = [];
    public int KeyVersion { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public static ServiceAccountPassword Create(Guid serviceAccountId)
    {
        if (serviceAccountId == Guid.Empty)
        {
            throw new DomainException("SERVICE_ACCOUNT_ID_REQUIRED", "A stored password must belong to a service account.");
        }

        return new ServiceAccountPassword(serviceAccountId);
    }

    public void Replace(
        Guid passwordVersion,
        byte[] ciphertext,
        byte[] nonce,
        byte[] tag,
        int keyVersion,
        DateTimeOffset utcNow)
    {
        if (passwordVersion == Guid.Empty || ciphertext.Length == 0 || nonce.Length != 12 || tag.Length != 16)
        {
            throw new DomainException("ACCOUNT_PASSWORD_BLOB_INVALID", "The encrypted password is incomplete.");
        }

        PasswordVersion = passwordVersion;
        Ciphertext = ciphertext;
        Nonce = nonce;
        Tag = tag;
        KeyVersion = keyVersion;
        UpdatedAtUtc = utcNow;
    }
}
