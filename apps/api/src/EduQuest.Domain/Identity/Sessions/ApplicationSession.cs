using EduQuest.Domain.Common;

namespace EduQuest.Domain.Identity.Sessions;

public sealed class ApplicationSession : EntityBase<Guid>
{
    private ApplicationSession(
        Guid id,
        Guid applicationUserId,
        string? clientIpAddress,
        string? userAgent,
        DateTimeOffset issuedAtUtc,
        DateTimeOffset expiresAtUtc)
        : base(id)
    {
        ApplicationUserId = applicationUserId;
        ClientIpAddress = clientIpAddress;
        UserAgent = userAgent?.Length > 512 ? userAgent[..512] : userAgent;
        IssuedAtUtc = issuedAtUtc;
        ExpiresAtUtc = expiresAtUtc;
    }

    private ApplicationSession()
    {
    }

    public Guid ApplicationUserId { get; private set; }
    public string? ClientIpAddress { get; private set; }
    public string? UserAgent { get; private set; }
    public DateTimeOffset IssuedAtUtc { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }
    public string? RevocationReason { get; private set; }
    public string? RevokedByActorId { get; private set; }

    public bool IsActiveAt(DateTimeOffset utcNow) =>
        RevokedAtUtc is null && ExpiresAtUtc > utcNow;

    internal static ApplicationSession Create(
        Guid applicationUserId,
        string? clientIpAddress,
        string? userAgent,
        DateTimeOffset issuedAtUtc,
        DateTimeOffset expiresAtUtc) =>
        new(Guid.CreateVersion7(), applicationUserId, clientIpAddress, userAgent, issuedAtUtc, expiresAtUtc);

    internal void Revoke(string reason, string actorId, DateTimeOffset utcNow)
    {
        if (RevokedAtUtc is not null)
        {
            return;
        }

        RevokedAtUtc = utcNow;
        RevocationReason = reason.Trim();
        RevokedByActorId = actorId;
    }
}
