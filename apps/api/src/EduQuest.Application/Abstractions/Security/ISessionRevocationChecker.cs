namespace EduQuest.Application.Abstractions.Security;

public sealed record SessionRevocationCheckResult(
    bool IsActive,
    string? RevocationCode = null,
    string? RevocationReason = null,
    IReadOnlyCollection<string>? Roles = null,
    IReadOnlyCollection<string>? Permissions = null)
{
    public static SessionRevocationCheckResult Active(
        IReadOnlyCollection<string>? roles = null,
        IReadOnlyCollection<string>? permissions = null) =>
        new(true, null, null, roles, permissions);

    public static SessionRevocationCheckResult Revoked(string code, string reason) =>
        new(false, code, reason);
}

public interface ISessionRevocationChecker
{
    Task<SessionRevocationCheckResult> CheckAsync(
        string actorId,
        Guid? sessionId,
        CancellationToken ct);

    Task<string?> ResolveActorIdForDevelopmentSessionAsync(Guid sessionId, CancellationToken ct) =>
        Task.FromResult<string?>(null);
}
