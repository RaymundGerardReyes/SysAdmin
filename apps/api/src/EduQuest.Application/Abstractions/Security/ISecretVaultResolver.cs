using EduQuest.Domain.Identity.Users;

namespace EduQuest.Application.Abstractions.Security;

public interface ISecretVaultResolver
{
    Task<string> ResolveSecretAsync(CredentialVaultReference reference, CancellationToken ct);
}
