namespace EduQuest.Application.Abstractions.Security;

public interface ICurrentActorContext
{
    bool IsAuthenticated { get; }
    string ActorId { get; }
    string ActorType { get; }
    Guid? SessionId { get; }
    string CorrelationId { get; }
    string? ClientIpAddress { get; }
    IReadOnlyCollection<string> Roles { get; }
    IReadOnlyCollection<string> Permissions { get; }
}
