namespace EduQuest.Application.Abstractions.Security;

/// <summary>
/// Request-scoped, memory-only carrier that passes a resolved credential secret from
/// RedeemCredentialReleaseHandler directly to the HTTP endpoint response without
/// exposing the plaintext secret to IdempotencyBehavior, audit trails, or persistence.
/// </summary>
public interface ICredentialRedemptionSecretBuffer
{
    void Put(Guid releaseId, string secretValue);
    string? Take(Guid releaseId);
}
