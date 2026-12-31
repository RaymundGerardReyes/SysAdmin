namespace EduQuest.Infrastructure.ZohoExpense;

/// <summary>The only place a real Zoho sign-in will be added.</summary>
public interface IZohoAccessTokenProvider
{
    Task<string> GetAccessTokenAsync(CancellationToken ct);
}

/// <summary>A fixed value for the local stand-in server. It is not a credential.</summary>
public sealed class LocalTestZohoAccessTokenProvider : IZohoAccessTokenProvider
{
    public const string TestToken = "local-test-token";

    public Task<string> GetAccessTokenAsync(CancellationToken ct) => Task.FromResult(TestToken);
}
