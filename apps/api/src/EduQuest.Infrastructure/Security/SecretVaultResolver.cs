using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Identity.Users;
using Microsoft.Extensions.Configuration;

namespace EduQuest.Infrastructure.Security;

public sealed class SecretVaultResolver(IConfiguration configuration) : ISecretVaultResolver
{
    public Task<string> ResolveSecretAsync(CredentialVaultReference reference, CancellationToken ct)
    {
        var separatorIndex = reference.ReferenceUri.IndexOf("://", StringComparison.Ordinal);
        var key = reference.ReferenceUri[(separatorIndex + 3)..];

        var value = Environment.GetEnvironmentVariable(key)
            ?? configuration[$"VaultSecrets:{key}"];

        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                $"Secret reference '{reference.ReferenceUri}' could not be resolved from configured vault/dotenvx providers.");
        }

        return Task.FromResult(value);
    }
}
