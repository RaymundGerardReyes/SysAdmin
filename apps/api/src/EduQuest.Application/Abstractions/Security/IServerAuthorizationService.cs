namespace EduQuest.Application.Abstractions.Security;

public sealed record AuthorizationRequest(
    string OperationName,
    bool IsMutation,
    string? TargetEntityType,
    string? TargetEntityId);

public sealed record AuthorizationDecision(
    bool IsAllowed,
    string? DenialCode = null,
    string? DenialReason = null)
{
    public static AuthorizationDecision Allow() => new(true);

    public static AuthorizationDecision Deny(string code, string reason) =>
        new(false, code, reason);
}

public interface IServerAuthorizationService
{
    Task<AuthorizationDecision> AuthorizeAsync(AuthorizationRequest request, CancellationToken ct);
}
