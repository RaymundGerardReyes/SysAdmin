namespace EduQuest.Application.Abstractions.Security;

public sealed record SessionRevocationCheckResult(
    bool IsActive,
    string? RevocationCode = null,
    string? RevocationReason = null)
{
    public static SessionRevocationCheckResult Active() => new(true);

    public static SessionRevocationCheckResult Revoked(string code, string reason) =>
        new(false, code, reason);
}

public interface ISessionRevocationChecker
{
    Task<SessionRevocationCheckResult> CheckAsync(
        string actorId,
        Guid? sessionId,
        CancellationToken ct);
}
