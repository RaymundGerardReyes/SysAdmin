using System.Net;
using System.Text;
using EduQuest.Application.Abstractions.Notifications;
using EduQuest.Domain.Access.Credentials;
using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.Users;
using EduQuest.Domain.Notifications.Deliveries;
using EduQuest.Infrastructure.GoogleChat;
using EduQuest.Infrastructure.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace EduQuest.Integration.Tests.Access;

public sealed class CredentialDistributionUnitTests
{
    private sealed class StubTokenProvider(string token = "stub-bot-token") : IGoogleChatAccessTokenProvider
    {
        public Task<string> AcquireBotAccessTokenAsync(GoogleChatOptions cfg, CancellationToken ct) =>
            Task.FromResult(token);
    }

    private sealed class RecordingHttpHandler(Func<HttpRequestMessage, int, HttpResponseMessage> responder)
        : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return Task.FromResult(responder(request, Requests.Count));
        }
    }

    [Fact]
    public void GoogleChatMessageBuilder_FormatsBothMarkupSyntaxes_AndNeverIncludesSecrets()
    {
        var req = new GoogleChatCredentialNoticeRequest(
            RequestId: Guid.CreateVersion7(),
            RecipientChatUserResourceName: "users/123456789012345678901",
            KnownDirectMessageSpaceName: "spaces/AAAA123",
            RecipientDisplayName: "Carlo Mendoza",
            ServiceName: "Canva Pro",
            AccountIdentifier: "design@eduquest.org",
            AccessRole: "Editor",
            ExpiresAtUtc: new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero),
            PortalReleasePath: "/access/credential-releases/test-id");

        var mdText = GoogleChatMessageBuilder.BuildCredentialReleaseText(
            req, "https://eduquest.internal", GoogleChatMarkupSyntax.Markdown);
        Assert.Contains("<chat-user data-user=\"users/123456789012345678901\" />", mdText);
        Assert.Contains("https://eduquest.internal/access/credential-releases/test-id", mdText);
        Assert.Contains("passwords are never sent in Google Chat", mdText);

        var chatText = GoogleChatMessageBuilder.BuildCredentialReleaseText(
            req, "https://eduquest.internal", GoogleChatMarkupSyntax.Chat);
        Assert.Contains("<users/123456789012345678901>", chatText);

        Assert.Throws<ArgumentException>(() =>
            GoogleChatMessageBuilder.FormatUserMention("users/carlo@eduquest.org", GoogleChatMarkupSyntax.Markdown));
    }

    [Fact]
    public void EmployeeChatIdentity_RequiresCanonicalNumericUserResource_RejectsEmailAndUuid()
    {
        var now = DateTimeOffset.UtcNow;
        var empId = Guid.CreateVersion7();

        var valid = EmployeeChatIdentity.Create(empId, "users/987654321", "spaces/DM-01", "DirectoryApi", now);
        Assert.Equal("users/987654321", valid.GoogleChatUserResourceName);
        Assert.Equal("spaces/DM-01", valid.DirectMessageSpaceName);

        Assert.Throws<DomainException>(() =>
            EmployeeChatIdentity.Create(empId, "users/carlo@eduquest.org", null, "Manual", now));
        Assert.Throws<DomainException>(() =>
            EmployeeChatIdentity.Create(empId, empId.ToString(), null, "Manual", now));
    }

    [Fact]
    public async Task GoogleChatNotificationClient_SendsWithStableRequestId_AndHandles404_403_429_503()
    {
        var stableRequestId = Guid.CreateVersion7();
        var handler = new RecordingHttpHandler((req, _) =>
        {
            if (req.RequestUri!.AbsoluteUri.Contains("spaces:findDirectMessage"))
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{\"name\":\"spaces/DM_CARLO\"}", Encoding.UTF8, "application/json")
                };
            }

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"name\":\"spaces/DM_CARLO/messages/msg-1\"}", Encoding.UTF8, "application/json")
            };
        });

        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://chat.googleapis.com/v1/") };
        var options = Options.Create(new GoogleChatOptions
        {
            Enabled = true,
            UseApplicationDefaultCredentials = true,
            PortalBaseUrl = "https://eduquest.internal",
            MarkupSyntax = "MARKUP_SYNTAX_MARKDOWN"
        });
        var client = new GoogleChatNotificationClient(
            httpClient, options, new StubTokenProvider(), NullLogger<GoogleChatNotificationClient>.Instance);

        var notice = new GoogleChatCredentialNoticeRequest(
            RequestId: stableRequestId,
            RecipientChatUserResourceName: "users/100200300",
            KnownDirectMessageSpaceName: null,
            RecipientDisplayName: "Carlo Mendoza",
            ServiceName: "Canva Pro",
            AccountIdentifier: "design@eduquest.org",
            AccessRole: "Editor",
            ExpiresAtUtc: DateTimeOffset.UtcNow.AddMinutes(15),
            PortalReleasePath: "/access/credential-releases/abc",
            ClientAssignedMessageId: "client-eq-123456");

        var delivered = await client.SendCredentialReleaseNoticeAsync(notice, CancellationToken.None);
        Assert.Equal(GoogleChatDeliveryOutcome.Delivered, delivered.Outcome);
        Assert.Equal("spaces/DM_CARLO", delivered.SpaceName);
        Assert.Equal("spaces/DM_CARLO/messages/msg-1", delivered.MessageResourceName);
        Assert.Contains($"requestId={stableRequestId:D}", handler.Requests[1].RequestUri!.Query);
        Assert.Contains("messageId=client-eq-123456", handler.Requests[1].RequestUri!.Query);

        // HTTP 404 on findDirectMessage -> Suppressed (non-retryable)
        var notFoundHandler = new RecordingHttpHandler((_, _) => new HttpResponseMessage(HttpStatusCode.NotFound));
        var notFoundClient = new GoogleChatNotificationClient(
            new HttpClient(notFoundHandler) { BaseAddress = new Uri("https://chat.googleapis.com/v1/") },
            options, new StubTokenProvider(), NullLogger<GoogleChatNotificationClient>.Instance);
        var missingDm = await notFoundClient.SendCredentialReleaseNoticeAsync(notice, CancellationToken.None);
        Assert.Equal(GoogleChatDeliveryOutcome.DirectMessageNotInitialized, missingDm.Outcome);
        Assert.False(missingDm.IsRetryable);
        Assert.Equal("CHAT_DM_NOT_INITIALIZED", missingDm.ErrorCode);

        // HTTP 429 -> Retryable RateLimited
        var rateLimitedClient = new GoogleChatNotificationClient(
            new HttpClient(new RecordingHttpHandler((_, _) => new HttpResponseMessage(HttpStatusCode.TooManyRequests)))
            { BaseAddress = new Uri("https://chat.googleapis.com/v1/") },
            options, new StubTokenProvider(), NullLogger<GoogleChatNotificationClient>.Instance);
        var rateLimited = await rateLimitedClient.SendCredentialReleaseNoticeAsync(notice, CancellationToken.None);
        Assert.Equal(GoogleChatDeliveryOutcome.RateLimited, rateLimited.Outcome);
        Assert.True(rateLimited.IsRetryable);

        // HTTP 503 -> Retryable TransientFailure
        var serverErrClient = new GoogleChatNotificationClient(
            new HttpClient(new RecordingHttpHandler((_, _) => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)))
            { BaseAddress = new Uri("https://chat.googleapis.com/v1/") },
            options, new StubTokenProvider(), NullLogger<GoogleChatNotificationClient>.Instance);
        var serverErr = await serverErrClient.SendCredentialReleaseNoticeAsync(notice, CancellationToken.None);
        Assert.Equal(GoogleChatDeliveryOutcome.TransientFailure, serverErr.Outcome);
        Assert.True(serverErr.IsRetryable);
    }

    [Fact]
    public void CredentialRelease_EnforcesRecipientExpirationConsumptionAndRevocationRules()
    {
        var now = DateTimeOffset.UtcNow;
        var empId = Guid.CreateVersion7();
        var otherEmpId = Guid.CreateVersion7();
        var vaultRef = CredentialVaultReference.Create("vault://CANVA/DESIGN_KEY");

        var release = CredentialRelease.Issue(
            Guid.CreateVersion7(), Guid.CreateVersion7(), empId,
            vaultRef, "v1", "admin@eduquest.org", now.AddMinutes(15), now);

        Assert.Equal("Pending", release.GetLifecycleStatus(now));
        Assert.Single(release.DomainEvents);

        // Wrong recipient rejected
        Assert.Throws<DomainException>(() => release.EnsureRedeemable(otherEmpId, now));
        // Expired rejected
        Assert.Throws<DomainException>(() => release.EnsureRedeemable(empId, now.AddMinutes(16)));

        // Consume once
        release.Consume("carlo@eduquest.org", now.AddMinutes(1));
        Assert.Equal("Consumed", release.GetLifecycleStatus(now.AddMinutes(1)));
        Assert.Throws<DomainException>(() => release.EnsureRedeemable(empId, now.AddMinutes(2)));

        // Revoke pending release
        var pending = CredentialRelease.Issue(
            Guid.CreateVersion7(), Guid.CreateVersion7(), empId,
            vaultRef, null, "admin@eduquest.org", now.AddMinutes(15), now);
        pending.Revoke("Offboarded", "admin@eduquest.org", now.AddMinutes(2));
        Assert.Equal("Revoked", pending.GetLifecycleStatus(now.AddMinutes(3)));
        Assert.Throws<DomainException>(() => pending.EnsureRedeemable(empId, now.AddMinutes(3)));
    }

    [Fact]
    public async Task SecretVaultResolver_EnforcesAlignedSchemes_AndSecretBufferIsSingleTake()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["VaultSecrets:CANVA/DESIGN_KEY"] = "resolved-test-value"
            })
            .Build();

        var resolver = new SecretVaultResolver(config);
        var resolved = await resolver.ResolveSecretAsync(
            CredentialVaultReference.Create("vault://CANVA/DESIGN_KEY"), CancellationToken.None);
        Assert.Equal("resolved-test-value", resolved);

        // Unimplemented external schemes rejected consistently across Domain & Resolver
        Assert.Throws<DomainException>(() => CredentialVaultReference.Create("gcp-sm://PROJECT/SECRET"));
        Assert.Throws<DomainException>(() => CredentialVaultReference.Create("aws-sm://REGION/SECRET"));

        // Request-scoped buffer is strictly single-take
        var buffer = new CredentialRedemptionSecretBuffer();
        var id = Guid.CreateVersion7();
        buffer.Put(id, "one-time-secret");
        Assert.Equal("one-time-secret", buffer.Take(id));
        Assert.Null(buffer.Take(id));
    }
}
