namespace EduQuest.Domain.Access.Accounts;

public enum ProviderVerificationStatus
{
    Unverified = 0,
    Verified = 1,
    VerificationFailed = 2,
    Stale = 3
}
