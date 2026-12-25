using EduQuest.Application.Abstractions.Security;

namespace EduQuest.Infrastructure.Security;

public sealed class CurrentActorContext : ICurrentActorContext, ICurrentActorContextAccessor
{
    public bool IsAuthenticated { get; private set; }
    public string ActorId { get; private set; } = "anonymous";
    public string ActorType { get; private set; } = "Anonymous";
    public Guid? SessionId { get; private set; }
    public string CorrelationId { get; private set; } = string.Empty;
    public string? ClientIpAddress { get; private set; }
    public IReadOnlyCollection<string> Roles { get; private set; } = [];
    public IReadOnlyCollection<string> Permissions { get; private set; } = [];

    public void SetCorrelationId(string correlationId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(correlationId);
        CorrelationId = correlationId;
    }

    public void SetClientIpAddress(string? clientIpAddress) => ClientIpAddress = clientIpAddress;

    public void SetAuthenticatedActor(AuthenticatedActorSnapshot actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        IsAuthenticated = true;
        ActorId = actor.ActorId;
        ActorType = actor.ActorType;
        SessionId = actor.SessionId;
        ClientIpAddress = actor.ClientIpAddress ?? ClientIpAddress;
        Roles = actor.Roles;
        Permissions = actor.Permissions;
    }
}
