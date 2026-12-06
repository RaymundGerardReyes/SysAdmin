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

public sealed class GoogleChatInboxApiClientUnitTests
{
    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) =>
            new(handler, disposeHandler: false) { BaseAddress = new Uri("https://chat.googleapis.com/v1/") };
    }

    private sealed class RecordingHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public List<Uri> RequestedUris { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestedUris.Add(request.RequestUri!);
            return Task.FromResult(responder(request));
        }
    }

    private sealed class StubConnRepo(GoogleChatConnection? conn) : IGoogleChatConnectionRepository
    {
        public int SaveCount { get; private set; }
        public Task<GoogleChatConnection?> GetByUserIdAsync(Guid applicationUserId, CancellationToken ct) => Task.FromResult(conn);
        public Task AddAsync(GoogleChatConnection connection, CancellationToken ct) => Task.CompletedTask;
        public Task SaveChangesDirectAsync(CancellationToken ct)
        {
            SaveCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class StubProtector : IGoogleChatTokenProtector
    {
        public Task<ProtectedTokenBlob> ProtectAsync(Guid userId, string kind, string plaintext, CancellationToken ct) =>
            Task.FromResult(ProtectedTokenBlob.Create(Encoding.UTF8.GetBytes(plaintext), new byte[12], new byte[16], 1));

        public Task<string> UnprotectAsync(Guid userId, string kind, ProtectedTokenBlob blob, CancellationToken ct) =>
            Task.FromResult(Encoding.UTF8.GetString(blob.Ciphertext));
    }

    private sealed class StubOAuth : IGoogleChatOAuthService
    {
        public bool IsEnabled => true;
        public IReadOnlyList<string> RequiredScopes => GoogleChatInboxOptions.DefaultRequiredScopes;
        public Task<Result<GoogleChatOAuthExchangeResult>> ExchangeAuthorizationCodeAsync(string code, CancellationToken ct) => throw new NotImplementedException();
        public Task<Result<GoogleChatOAuthRefreshResult>> RefreshAccessTokenAsync(string refreshToken, CancellationToken ct) => throw new NotImplementedException();
        public Task RevokeTokenBestEffortAsync(string token, CancellationToken ct) => Task.CompletedTask;
    }

    private static GoogleChatConnection CreateConnectedUser(Guid userId, string grantedScopes)
    {
        var now = DateTimeOffset.UtcNow;
        var blob = ProtectedTokenBlob.Create(Encoding.UTF8.GetBytes("access-token-stub"), new byte[12], new byte[16], 1);
        return GoogleChatConnection.Create(
            userId,
            "106723330217510040853",
            "admin@eduquest.org",
            grantedScopes,
            blob,
            now.AddHours(1),
            blob,
            now);
    }

    [Fact]
    public async Task SendMessageAsync_AttachesDeterministicRequestId_AcrossIdenticalIdempotencyKeys()
    {
        var userId = Guid.CreateVersion7();
        var conn = CreateConnectedUser(userId, "openid https://www.googleapis.com/auth/chat.messages.create");
        var tokenService = new GoogleChatUserTokenService(new StubConnRepo(conn), new StubProtector(), new StubOAuth(), TimeProvider.System);
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                "{\"name\":\"spaces/2IZ96aAAAAE/messages/m1\",\"text\":\"Hello\",\"createTime\":\"2026-12-06T12:00:00Z\"}",
                Encoding.UTF8, "application/json")
        });

        var client = new GoogleChatUserApiClient(
            new StubHttpClientFactory(handler),
            tokenService,
            memberNameResolver: null!,
            NullLogger<GoogleChatUserApiClient>.Instance);

        var first = await client.SendMessageAsync(userId, "2IZ96aAAAAE", "Hello", null, CancellationToken.None, "gchat-send-retry-1");
        var second = await client.SendMessageAsync(userId, "2IZ96aAAAAE", "Hello", null, CancellationToken.None, "gchat-send-retry-1");
        var third = await client.SendMessageAsync(userId, "2IZ96aAAAAE", "Hello", null, CancellationToken.None, "gchat-send-different-2");

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.True(third.IsSuccess);
        Assert.Equal(3, handler.RequestedUris.Count);
        Assert.Contains("requestId=", handler.RequestedUris[0].Query);
        Assert.Equal(handler.RequestedUris[0].Query, handler.RequestedUris[1].Query);
        Assert.NotEqual(handler.RequestedUris[0].Query, handler.RequestedUris[2].Query);
    }

    [Fact]
    public async Task SendMessageAsync_MissingWriteScope_MarksReauthRequired_AndSkipsHttpPost()
    {
        var userId = Guid.CreateVersion7();
        var conn = CreateConnectedUser(userId, "openid email https://www.googleapis.com/auth/chat.spaces.readonly");
        var repo = new StubConnRepo(conn);
        var tokenService = new GoogleChatUserTokenService(repo, new StubProtector(), new StubOAuth(), TimeProvider.System);
        var handler = new RecordingHandler(_ => throw new InvalidOperationException("HTTP must not be called when write scope is missing."));

        var client = new GoogleChatUserApiClient(
            new StubHttpClientFactory(handler),
            tokenService,
            memberNameResolver: null!,
            NullLogger<GoogleChatUserApiClient>.Instance);

        var result = await client.SendMessageAsync(userId, "2IZ96aAAAAE", "Hello", null, CancellationToken.None, "idem-1");

        Assert.True(result.IsFailure);
        Assert.Equal("GCHAT_WRITE_SCOPE_MISSING", result.Error.Code);
        Assert.Equal(GoogleChatConnectionStatus.ReauthRequired, conn.Status);
        Assert.Equal(1, repo.SaveCount);
        Assert.Empty(handler.RequestedUris);
    }

    [Fact]
    public async Task SendMessageAsync_404AppNotFound_PreservesGoogleNotFoundStatusAndDetail()
    {
        var userId = Guid.CreateVersion7();
        var conn = CreateConnectedUser(userId, "https://www.googleapis.com/auth/chat.messages.create");
        var tokenService = new GoogleChatUserTokenService(new StubConnRepo(conn), new StubProtector(), new StubOAuth(), TimeProvider.System);
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound)
        {
            Content = new StringContent(
                "{\"error\":{\"code\":404,\"message\":\"Google Chat app not found. To create a Chat app, you must turn on the Chat API and configure the app in the Google Cloud console.\",\"status\":\"NOT_FOUND\"}}",
                Encoding.UTF8, "application/json")
        });

        var client = new GoogleChatUserApiClient(
            new StubHttpClientFactory(handler),
            tokenService,
            memberNameResolver: null!,
            NullLogger<GoogleChatUserApiClient>.Instance);

        var result = await client.SendMessageAsync(userId, "2IZ96aAAAAE", "Hello", null, CancellationToken.None, "idem-404");

        Assert.True(result.IsFailure);
        Assert.Equal("GCHAT_SEND_MESSAGE_FAILED", result.Error.Code);
        Assert.Contains("[NOT_FOUND]", result.Error.Message);
        Assert.Contains("Google Chat app not found", result.Error.Message);
    }

    [Fact]
    public async Task OutboxUserSender_MissingWriteScope_ReturnsAuthenticationFailed_NonRetryable()
    {
        var userId = Guid.CreateVersion7();
        var conn = CreateConnectedUser(userId, "openid https://www.googleapis.com/auth/chat.spaces.readonly");
        var tokenService = new GoogleChatUserTokenService(new StubConnRepo(conn), new StubProtector(), new StubOAuth(), TimeProvider.System);
        var handler = new RecordingHandler(_ => throw new InvalidOperationException("HTTP must not run."));

        var sender = new GoogleChatUserCredentialNoticeSender(
            new StubHttpClientFactory(handler),
            tokenService,
            Options.Create(new GoogleChatOptions()),
            new ConfigurationBuilder().Build(),
            NullLogger<GoogleChatUserCredentialNoticeSender>.Instance);

        var res = await sender.SendCredentialReleaseNoticeAsUserAsync(
            new GoogleChatUserCredentialNoticeRequest(
                userId, Guid.CreateVersion7(), "user@eduquest.org", "users/12345", "spaces/2IZ96aAAAAE",
                "Test User", "Canva", "design@eduquest.org", "Editor", DateTimeOffset.UtcNow.AddMinutes(15), "/access/credential-releases/1"),
            CancellationToken.None);

        Assert.Equal(GoogleChatDeliveryOutcome.AuthenticationFailed, res.Delivery.Outcome);
        Assert.False(res.Delivery.IsRetryable);
        Assert.Equal("GCHAT_WRITE_SCOPE_MISSING", res.Delivery.ErrorCode);
    }
}
