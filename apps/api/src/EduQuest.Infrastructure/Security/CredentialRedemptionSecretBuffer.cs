using EduQuest.Application.Abstractions.Security;

namespace EduQuest.Infrastructure.Security;

public sealed class CredentialRedemptionSecretBuffer : ICredentialRedemptionSecretBuffer
{
    private readonly Dictionary<Guid, string> _secrets = [];

    public void Put(Guid releaseId, string secretValue)
    {
        _secrets[releaseId] = secretValue;
    }

    public string? Take(Guid releaseId)
    {
        if (_secrets.Remove(releaseId, out var value))
        {
            return value;
        }
        return null;
    }
}
