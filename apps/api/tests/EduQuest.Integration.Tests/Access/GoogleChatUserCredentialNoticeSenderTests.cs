using System.Net;
using System.Text;
using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Application.Abstractions.Notifications;
using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.GoogleChat;
using EduQuest.Infrastructure.GoogleChat;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace EduQuest.Integration.Tests.Access;

public sealed class GoogleChatUserCredentialNoticeSenderTests
{
    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) =>
            new(handler, disposeHandler: false) { BaseAddress = new Uri("https://chat.googleapis.com/v1/") };
    }

    private sealed class RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public List<string> RequestedUrls { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestedUrls.Add($"{request.Method} {request.RequestUri}");
            return Task.FromResult(responder(request));
        }
    }

    private sealed class StubConnRepo(GoogleChatConnection? conn) : IGoogleChatConnectionRepository
    {
        public Task<GoogleChatConnection?> GetByUserIdAsync(Guid applicationUserId, CancellationToken ct) => Task.FromResult(conn);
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

    private sealed class StubOAuth(bool enabled = true) : IGoogleChatOAuthService
    {
        public bool IsEnabled => enabled;
        public IReadOnlyList<string> RequiredScopes => GoogleChatInboxOptions.DefaultRequiredScopes;
        public Task<Result<GoogleChatOAuthExchangeResult>> ExchangeAuthorizationCodeAsync(string code, CancellationToken ct) => throw new NotImplementedException();
        public Task<Result<GoogleChatOAuthRefreshResult>> RefreshAccessTokenAsync(string refreshToken, CancellationToken ct) => throw new NotImplementedException();
        public Task RevokeTokenBestEffortAsync(string token, CancellationToken ct) => Task.CompletedTask;
    }

    private static (GoogleChatUserCredentialNoticeSender Sender, RecordingHandler Handler) CreateSender(
        Guid issuerId,
        Func<HttpRequestMessage, HttpResponseMessage> responder,
        string? portalBaseUrl = null)
    {
        var now = DateTimeOffset.UtcNow;
        var blob = ProtectedTokenBlob.Create(Encoding.UTF8.GetBytes("valid-user-token"), new byte[12], new byte[16], 1);
        var conn = GoogleChatConnection.Create(issuerId, "111000222", "admin@eduquest.org", "chat.messages.create", blob, now.AddHours(1), blob, now);

        var tokenService = new GoogleChatUserTokenService(
            new StubConnRepo(conn), new StubProtector(), new StubOAuth(true), TimeProvider.System);

        var handler = new RecordingHandler(responder);
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["NEXT_PUBLIC_APP_URL"] = portalBaseUrl is null ? "https://portal.eduquest.local" : null
            })
            .Build();

        var sender = new GoogleChatUserCredentialNoticeSender(
            new StubHttpClientFactory(handler),
            tokenService,
            Options.Create(new GoogleChatOptions { PortalBaseUrl = portalBaseUrl ?? string.Empty }),
            config,
            NullLogger<GoogleChatUserCredentialNoticeSender>.Instance);

        return (sender, handler);
    }

    [Fact]
    public void BuildUserAuthCredentialReleaseText_UsesCanonicalMentionOrDisplayName_AndNeverContainsSecrets()
    {
        var reqWithNumeric = new GoogleChatCredentialNoticeRequest(
            Guid.CreateVersion7(), "users/999888777", "spaces/DM1", "Carlo Mendoza",
            "Canva Pro", "design@eduquest.org", "Editor",
            new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero),
            "/access/credential-releases/rel-1");

        var text1 = GoogleChatMessageBuilder.BuildUserAuthCredentialReleaseText(reqWithNumeric, "http://localhost:3000");
        Assert.Contains("<users/999888777>", text1);
        Assert.Contains("http://localhost:3000/access/credential-releases/rel-1", text1);
        Assert.Contains("passwords are never sent in Google Chat", text1);

        var reqWithoutNumeric = reqWithNumeric with { RecipientChatUserResourceName = "" };
        var text2 = GoogleChatMessageBuilder.BuildUserAuthCredentialReleaseText(reqWithoutNumeric, "http://localhost:3000");
        Assert.Contains("Hi Carlo Mendoza,", text2);
        Assert.DoesNotContain("<users/", text2);
    }

    [Fact]
    public async Task SendCredentialReleaseNoticeAsUserAsync_ResolvesDmByEmail_DiscoversCounterparty_AndSends()
    {
        var issuerId = Guid.CreateVersion7();
        var requestId = Guid.CreateVersion7();

        var (sender, handler) = CreateSender(issuerId, req =>
        {
            var url = req.RequestUri!.AbsoluteUri;
            if (url.Contains("spaces:findDirectMessage"))
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{\"name\":\"spaces/2IZ96aAAAAE\"}", Encoding.UTF8, "application/json")
                };
            }
            if (url.Contains("/members"))
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        "{\"memberships\":[{\"member\":{\"name\":\"users/111000222\",\"type\":\"HUMAN\"}},{\"member\":{\"name\":\"users/555666777\",\"type\":\"HUMAN\",\"displayName\":\"Wiz Test\"}}]}",
                        Encoding.UTF8, "application/json")
                };
            }
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"name\":\"spaces/2IZ96aAAAAE/messages/msg-99\"}", Encoding.UTF8, "application/json")
            };
        });

        var result = await sender.SendCredentialReleaseNoticeAsUserAsync(
            new GoogleChatUserCredentialNoticeRequest(
                issuerId, requestId, "wizaa0210@gmail.com", null, null, "Wiz Test",
                "Canva Pro", "design@eduquest.org", "Editor",
                DateTimeOffset.UtcNow.AddMinutes(15), "/access/credential-releases/abc", "client-eq-12345"),
            CancellationToken.None);

        Assert.Equal(GoogleChatDeliveryOutcome.Delivered, result.Delivery.Outcome);
        Assert.Equal("spaces/2IZ96aAAAAE", result.Delivery.SpaceName);
        Assert.Equal("spaces/2IZ96aAAAAE/messages/msg-99", result.Delivery.MessageResourceName);
        Assert.Equal("users/555666777", result.DiscoveredUserResourceName);
        Assert.Contains(handler.RequestedUrls, u => u.Contains("spaces:findDirectMessage?name=users%2Fwizaa0210%40gmail.com"));
        Assert.Contains(handler.RequestedUrls, u => u.Contains($"spaces/2IZ96aAAAAE/messages?requestId={requestId:D}"));
    }

    [Fact]
    public async Task SendCredentialReleaseNoticeAsUserAsync_SurfacesAppNotFoundErrorClearly()
    {
        var issuerId = Guid.CreateVersion7();
        var (sender, _) = CreateSender(issuerId, _ => new HttpResponseMessage(HttpStatusCode.NotFound)
        {
            Content = new StringContent(
                "{\"error\":{\"code\":404,\"message\":\"Google Chat app not found. To create a Chat app, you must turn on the Chat API and configure the app in the Google Cloud console.\"}}",
                Encoding.UTF8, "application/json")
        });

        var result = await sender.SendCredentialReleaseNoticeAsUserAsync(
            new GoogleChatUserCredentialNoticeRequest(
                issuerId, Guid.CreateVersion7(), "wizaa0210@gmail.com", "users/555666777", "spaces/2IZ96aAAAAE",
                "Wiz Test", "Canva Pro", "design@eduquest.org", "Editor",
                DateTimeOffset.UtcNow.AddMinutes(15), "/access/credential-releases/abc"),
            CancellationToken.None);

        Assert.Equal(GoogleChatDeliveryOutcome.NotConfigured, result.Delivery.Outcome);
        Assert.False(result.Delivery.IsRetryable);
        Assert.Equal("GOOGLE_CHAT_APP_NOT_CONFIGURED", result.Delivery.ErrorCode);
        Assert.Contains("Google Chat app not found", result.Delivery.SafeErrorMessage);
    }
}
