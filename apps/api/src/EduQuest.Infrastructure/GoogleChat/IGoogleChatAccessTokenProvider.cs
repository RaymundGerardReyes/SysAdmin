using Google.Apis.Auth.OAuth2;

namespace EduQuest.Infrastructure.GoogleChat;

public interface IGoogleChatAccessTokenProvider
{
    Task<string> AcquireBotAccessTokenAsync(GoogleChatOptions cfg, CancellationToken ct);
}

public sealed class GoogleChatBotAccessTokenProvider : IGoogleChatAccessTokenProvider
{
    public async Task<string> AcquireBotAccessTokenAsync(GoogleChatOptions cfg, CancellationToken ct)
    {
        GoogleCredential credential;
        if (!string.IsNullOrWhiteSpace(cfg.ServiceAccountJson))
        {
            credential = CredentialFactory
                .FromJson<ServiceAccountCredential>(cfg.ServiceAccountJson)
                .ToGoogleCredential()
                .CreateScoped(GoogleChatNotificationClient.ChatBotScope);
        }
        else if (!string.IsNullOrWhiteSpace(cfg.ServiceAccountJsonPath))
        {
            var json = await File.ReadAllTextAsync(cfg.ServiceAccountJsonPath, ct);
            credential = CredentialFactory
                .FromJson<ServiceAccountCredential>(json)
                .ToGoogleCredential()
                .CreateScoped(GoogleChatNotificationClient.ChatBotScope);
        }
        else
        {
            credential = (await GoogleCredential.GetApplicationDefaultAsync(ct))
                .CreateScoped(GoogleChatNotificationClient.ChatBotScope);
        }

        var token = await ((ITokenAccess)credential).GetAccessTokenForRequestAsync(cancellationToken: ct);
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new InvalidOperationException("Google OAuth returned an empty access token.");
        }
        return token;
    }
}
