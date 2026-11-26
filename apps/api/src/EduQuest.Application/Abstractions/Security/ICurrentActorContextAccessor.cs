namespace EduQuest.Application.Abstractions.Security;

public sealed record AuthenticatedActorSnapshot(
    string ActorId,
    string ActorType,
    Guid? SessionId,
    string? ClientIpAddress,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<string> Permissions);

/// <summary>
/// Write-side actor context restricted strictly to EduQuest.Api edge middlewares.
/// Handlers and interceptors inject read-only ICurrentActorContext.
/// </summary>
public interface ICurrentActorContextAccessor
{
    void SetCorrelationId(string correlationId);
    void SetClientIpAddress(string? clientIpAddress);
    void SetAuthenticatedActor(AuthenticatedActorSnapshot actor);
}
