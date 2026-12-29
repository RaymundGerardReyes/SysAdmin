using System.Net;
using System.Text;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Application.Abstractions.Notifications;
using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.GoogleChat;
using EduQuest.Infrastructure.GoogleChat;
using EduQuest.Infrastructure.Observability;
using EduQuest.Infrastructure.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace EduQuest.Integration.Tests.Access;

public sealed class SensitiveLogMaskerAndDiagnosticsUnitTests
{
    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) =>
            new(handler, disposeHandler: false) { BaseAddress = new Uri("https://chat.googleapis.com/v1/") };
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(responder(request));
    }

    private sealed class StubConnRepo(GoogleChatConnection conn) : IGoogleChatConnectionRepository
    {
        public Task<GoogleChatConnection?> GetByUserIdAsync(Guid applicationUserId, CancellationToken ct) => Task.FromResult<GoogleChatConnection?>(conn);
        public Task AddAsync(GoogleChatConnection connection, CancellationToken ct) => Task.CompletedTask;
        public Task SaveChangesDirectAsync(CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class StubProtector : IGoogleChatTokenProtector
    {
        public Task<ProtectedTokenBlob> ProtectAsync(Guid userId, string kind, string plaintext, CancellationToken ct) =>
            Task.FromResult(ProtectedTokenBlob.Create(Encoding.UTF8.GetBytes(plaintext), new byte[12], new byte[16], 1));

        public Task<string> UnprotectAsync(Guid userId, string kind, ProtectedTokenBlob blob, CancellationToken ct) =>
            Task.FromResult(Encoding.UTF8.GetString(blob.Ciphertext));
    }

    private sealed class StubOAuthWithProject(string? projectNumber) : IGoogleChatOAuthService
    {
        public bool IsEnabled => true;
        public IReadOnlyList<string> RequiredScopes => GoogleChatInboxOptions.DefaultRequiredScopes;
        public string? ActiveGcpProjectNumber => projectNumber;
        public Task<Result<GoogleChatOAuthExchangeResult>> ExchangeAuthorizationCodeAsync(string code, CancellationToken ct) => throw new NotImplementedException();
        public Task<Result<GoogleChatOAuthRefreshResult>> RefreshAccessTokenAsync(string refreshToken, CancellationToken ct) => throw new NotImplementedException();
        public Task RevokeTokenBestEffortAsync(string token, CancellationToken ct) => Task.CompletedTask;
    }

    private static GoogleChatConnection CreateConnectedUser(Guid userId, string email)
    {
        var now = DateTimeOffset.UtcNow;
        var blob = ProtectedTokenBlob.Create(Encoding.UTF8.GetBytes("access-token-stub"), new byte[12], new byte[16], 1);
        return GoogleChatConnection.Create(
            userId, "100000000000000000001", email,
            "openid https://www.googleapis.com/auth/chat.messages.create",
            blob, now.AddHours(1), blob, now);
    }

    [Fact]
    public void SensitiveLogMasker_MasksApproximately70PercentOfEmailsTokensAndClientIds()
    {
        var maskedEmail = SensitiveLogMasker.MaskEmail("exampleworkspaceuser@gmail.com");
        Assert.DoesNotContain("exampleworkspaceuser", maskedEmail);
        Assert.DoesNotContain("gmail", maskedEmail);
        Assert.Contains("***", maskedEmail);
        Assert.EndsWith(".com", maskedEmail);

        var maskedSpace = SensitiveLogMasker.MaskToken("spaces/2IZ96aAAAAE");
        Assert.StartsWith("spaces/", maskedSpace);
        Assert.DoesNotContain("2IZ96aAAAAE", maskedSpace);
        Assert.Contains("***", maskedSpace);

        var maskedClient = SensitiveLogMasker.MaskClientId("123456789012-exampleclientid0000000000000test.apps.googleusercontent.com");
        Assert.DoesNotContain("123456789012", maskedClient);
        Assert.DoesNotContain("exampleclientid0000000000000test", maskedClient);
        Assert.Contains("***", maskedClient);
    }

    [Fact]
    public void GoogleChatOAuthService_ActiveGcpProjectNumber_ExtractsNumericPrefixFromClientId()
    {
        var oauth = new GoogleChatOAuthService(
            new StubHttpClientFactory(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK))),
            secretVaultResolver: null!,
            Options.Create(new GoogleChatInboxOptions
            {
                Enabled = true,
                ClientId = "123456789012-exampleclientid0000000000000test.apps.googleusercontent.com"
            }),
            Options.Create(new GoogleOidcOptions()),
            TimeProvider.System,
            NullLogger<GoogleChatOAuthService>.Instance);

        Assert.Equal("123456789012", oauth.ActiveGcpProjectNumber);
    }

    [Fact]
    public async Task SendMessageAsync_404AppNotFound_IncludesGcpProjectNumberAndGmailWorkspaceHint()
    {
        const string body = "{\"error\":{\"code\":404,\"message\":\"Google Chat app not found. To create a Chat app, you must turn on the Chat API and configure the app in the Google Cloud console.\",\"status\":\"NOT_FOUND\"}}";
        var userId = Guid.CreateVersion7();

        var gmailClient = new GoogleChatUserApiClient(
            new StubHttpClientFactory(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent(body, Encoding.UTF8, "application/json") })),
            new GoogleChatUserTokenService(new StubConnRepo(CreateConnectedUser(userId, "exampleworkspaceuser@gmail.com")), new StubProtector(), new StubOAuthWithProject("123456789012"), TimeProvider.System),
            memberNameResolver: null!,
            NullLogger<GoogleChatUserApiClient>.Instance);

        var gmailResult = await gmailClient.SendMessageAsync(userId, "2IZ96aAAAAE", "Hello", null, CancellationToken.None, "idem-gmail");
        Assert.True(gmailResult.IsFailure);
        Assert.Contains("[NOT_FOUND]", gmailResult.Error.Message);
        Assert.Contains("GCP project 123456789012", gmailResult.Error.Message);
        Assert.Contains("Personal @gmail.com", gmailResult.Error.Message);
        Assert.Contains("personal use", gmailResult.Error.Message);

        var workspaceClient = new GoogleChatUserApiClient(
            new StubHttpClientFactory(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent(body, Encoding.UTF8, "application/json") })),
            new GoogleChatUserTokenService(new StubConnRepo(CreateConnectedUser(userId, "admin@eduquest.org")), new StubProtector(), new StubOAuthWithProject("123456789012"), TimeProvider.System),
            memberNameResolver: null!,
            NullLogger<GoogleChatUserApiClient>.Instance);

        var workspaceResult = await workspaceClient.SendMessageAsync(userId, "2IZ96aAAAAE", "Hello", null, CancellationToken.None, "idem-ws");
        Assert.True(workspaceResult.IsFailure);
        Assert.Contains("GCP project 123456789012", workspaceResult.Error.Message);
        Assert.DoesNotContain("Personal @gmail.com", workspaceResult.Error.Message);
    }

    [Fact]
    public async Task OutboxUserSender_404AppNotFound_IncludesGcpProjectAndGmailWorkspaceHint()
    {
        const string body = "{\"error\":{\"code\":404,\"message\":\"Google Chat app not found.\",\"status\":\"NOT_FOUND\"}}";
        var userId = Guid.CreateVersion7();
        var sender = new GoogleChatUserCredentialNoticeSender(
            new StubHttpClientFactory(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent(body, Encoding.UTF8, "application/json") })),
            new GoogleChatUserTokenService(new StubConnRepo(CreateConnectedUser(userId, "tester@gmail.com")), new StubProtector(), new StubOAuthWithProject("123456789012"), TimeProvider.System),
            Options.Create(new GoogleChatOptions()),
            new ConfigurationBuilder().Build(),
            NullLogger<GoogleChatUserCredentialNoticeSender>.Instance);

        var res = await sender.SendCredentialReleaseNoticeAsUserAsync(
            new GoogleChatUserCredentialNoticeRequest(
                userId, Guid.CreateVersion7(), "user@eduquest.org", "users/12345", "spaces/2IZ96aAAAAE",
                "Test User", "Canva", "design@eduquest.org", "Editor", DateTimeOffset.UtcNow.AddMinutes(15), "/access/credential-releases/1"),
            CancellationToken.None);

        Assert.Equal(GoogleChatDeliveryOutcome.NotConfigured, res.Delivery.Outcome);
        Assert.False(res.Delivery.IsRetryable);
        Assert.Equal("GOOGLE_CHAT_APP_NOT_CONFIGURED", res.Delivery.ErrorCode);
        Assert.Contains("GCP project 123456789012", res.Delivery.SafeErrorMessage);
        Assert.Contains("personal use", res.Delivery.SafeErrorMessage);
    }
}
