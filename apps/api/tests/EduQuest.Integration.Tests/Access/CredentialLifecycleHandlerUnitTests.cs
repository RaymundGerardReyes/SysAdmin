using System.Net;
using System.Text;
using EduQuest.Application.Abstractions.Notifications;
using EduQuest.Application.Features.Access;
using EduQuest.Application.Features.Access.Assignments.Commands.RemoveEmployeeAccess;
using EduQuest.Application.Features.Access.Credentials.Commands;
using EduQuest.Application.Features.Notifications.ChatIdentities;
using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Access.Assignments;
using EduQuest.Domain.Access.Credentials;
using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.Users;
using EduQuest.Domain.Notifications.Deliveries;
using EduQuest.Domain.Notifications.Rules;
using EduQuest.Infrastructure.GoogleChat;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace EduQuest.Integration.Tests.Access;

public sealed class CredentialLifecycleHandlerUnitTests
{
    [Fact]
    public async Task RemoveEmployeeAccessHandler_SynchronouslyRevokesPendingCredentialReleases_AndPreservesDomainEvent()
    {
        var now = DateTimeOffset.UtcNow;
        var assignment = AccessAssignment.Grant(
            Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(),
            "Editor", "admin@eduquest.org", now);
        assignment.ClearDomainEvents();

        var releaseRepo = new RecordingCredentialReleaseRepository();
        var handler = new RemoveEmployeeAccessHandler(
            new FakeAccessAssignmentRepository(assignment),
            releaseRepo,
            new FakeLifecycleActorContext(),
            TimeProvider.System);

        var result = await handler.HandleAsync(
            new RemoveEmployeeAccessCommand(assignment.Id, "Role change", assignment.RowVersion, "idem-rm-1"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Removed", result.Value.Status);
        Assert.Equal(assignment.Id, releaseRepo.RevokedAssignmentId);
        Assert.Contains("Role change", releaseRepo.RevocationReasonCaptured);
        Assert.Single(assignment.DomainEvents);
        Assert.IsType<EmployeeAccessRemovedDomainEvent>(assignment.DomainEvents.First());
    }

    [Fact]
    public async Task UpdateServiceAccountHandler_RevokesStaleReleases_AndEmitsRotationEvent_OnlyWhenPasswordChanges()
    {
        var account = ServiceAccount.Create(
            Guid.CreateVersion7(),
            AccountIdentifier.Create("design@eduquest.org"),
            "Design Shared",
            isSharedAccount: true);
        var vault = new FakeAccountPasswordVault();
        var firstRef = await vault.StoreAsync(account.Id, "first-pass", CancellationToken.None);
        account.UpdateDetails(account.DisplayLabel, firstRef);

        var releaseRepo = new RecordingCredentialReleaseRepository();
        var handler = new UpdateServiceAccountHandler(
            new FakeServiceAccountRepository(account),
            releaseRepo,
            vault,
            new FakeLifecycleActorContext(),
            TimeProvider.System);

        var labelOnly = await handler.HandleAsync(
            new UpdateServiceAccountCommand(account.Id, "Design Shared Renamed", null, false, account.RowVersion, "idem-upd-1"),
            CancellationToken.None);
        Assert.True(labelOnly.IsSuccess);
        Assert.Null(releaseRepo.RevokedServiceAccountId);
        Assert.Empty(account.DomainEvents);

        var rotated = await handler.HandleAsync(
            new UpdateServiceAccountCommand(account.Id, "Design Shared Renamed", new AccountPasswordInput("second-pass"), false, account.RowVersion, "idem-upd-2"),
            CancellationToken.None);
        Assert.True(rotated.IsSuccess);
        Assert.Equal(account.Id, releaseRepo.RevokedServiceAccountId);
        Assert.True(rotated.Value.HasStoredPassword);
        Assert.Equal(account.CredentialVaultRef!.ReferenceUri, releaseRepo.ExcludedVaultRefUri);
        var evt = Assert.IsType<ServiceAccountCredentialRefRotatedDomainEvent>(Assert.Single(account.DomainEvents));
        Assert.Equal(firstRef.ReferenceUri, evt.PreviousVaultRefUri);
        Assert.NotEqual(firstRef.ReferenceUri, evt.NewVaultRefUri);

        var removed = await handler.HandleAsync(
            new UpdateServiceAccountCommand(account.Id, "Design Shared Renamed", null, true, account.RowVersion, "idem-upd-3"),
            CancellationToken.None);
        Assert.False(removed.Value.HasStoredPassword);
        Assert.Null(account.CredentialVaultRef);
    }

    [Fact]
    public async Task RevokeCredentialReleaseHandler_RevokesPending_AndRejectsAlreadyConsumed()
    {
        var now = DateTimeOffset.UtcNow;
        var release = CredentialRelease.Issue(
            Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(),
            CredentialVaultReference.Create("vault://CANVA/KEY_V1"),
            null, "admin@eduquest.org", now.AddMinutes(15), now);

        var handler = new RevokeCredentialReleaseHandler(
            new RecordingCredentialReleaseRepository(release),
            new FakeLifecycleActorContext(),
            TimeProvider.System);

        var revoked = await handler.HandleAsync(
            new RevokeCredentialReleaseCommand(release.Id, "Issued in error", "idem-rev-1"),
            CancellationToken.None);
        Assert.True(revoked.IsSuccess);
        Assert.Equal("Revoked", revoked.Value.LifecycleStatus);

        var consumed = CredentialRelease.Issue(
            Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(),
            CredentialVaultReference.Create("vault://CANVA/KEY_V1"),
            null, "admin@eduquest.org", now.AddMinutes(15), now);
        consumed.Consume("carlo@eduquest.org", now.AddMinutes(1));

        var handler2 = new RevokeCredentialReleaseHandler(
            new RecordingCredentialReleaseRepository(consumed),
            new FakeLifecycleActorContext(),
            TimeProvider.System);

        var conflict = await handler2.HandleAsync(
            new RevokeCredentialReleaseCommand(consumed.Id, "Too late", "idem-rev-2"),
            CancellationToken.None);
        Assert.False(conflict.IsSuccess);
        Assert.Equal(ErrorType.Conflict, conflict.Error.Type);
        Assert.Equal("CREDENTIAL_RELEASE_ALREADY_CONSUMED", conflict.Error.Code);
    }

    [Fact]
    public async Task RecordGoogleChatOnboardingEventHandler_MapsVerifiedCorporateEmail_AndRejectsUnknownEmail()
    {
        var empId = Guid.CreateVersion7();
        var repo = new InMemoryChatIdentityRepository(empId, "carlo@eduquest.org");
        var handler = new RecordGoogleChatOnboardingEventHandler(repo, TimeProvider.System);

        var missing = await handler.HandleAsync(
            new RecordGoogleChatOnboardingEventCommand("unknown@eduquest.org", "users/111222", "spaces/DM1", "idem-ob-1"),
            CancellationToken.None);
        Assert.False(missing.IsSuccess);
        Assert.Equal(ErrorType.NotFound, missing.Error.Type);

        var ok = await handler.HandleAsync(
            new RecordGoogleChatOnboardingEventCommand("carlo@eduquest.org", "users/111222", "spaces/DM1", "idem-ob-2"),
            CancellationToken.None);
        Assert.True(ok.IsSuccess);
        Assert.Equal(empId, ok.Value.EmployeeId);
        Assert.Equal("ChatAddedToSpace", ok.Value.ResolutionSource);
        Assert.Equal("spaces/DM1", ok.Value.DirectMessageSpaceName);
    }

    [Fact]
    public async Task GoogleChatRetry_ReusesIdenticalRequestId_AndNotificationPreservesAppendOnlyAttempts()
    {
        var stableRequestId = Guid.CreateVersion7();
        var httpHandler = new SequenceHttpHandler((_, callIndex) =>
            callIndex == 1
                ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
                : new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{\"name\":\"spaces/DM1/messages/msg-ok\"}", Encoding.UTF8, "application/json")
                });

        var client = new GoogleChatNotificationClient(
            new HttpClient(httpHandler) { BaseAddress = new Uri("https://chat.googleapis.com/v1/") },
            Options.Create(new GoogleChatOptions
            {
                Enabled = true,
                UseApplicationDefaultCredentials = true,
                PortalBaseUrl = "https://eduquest.internal",
                MarkupSyntax = "MARKUP_SYNTAX_MARKDOWN"
            }),
            new StubChatTokenProvider(),
            NullLogger<GoogleChatNotificationClient>.Instance);

        var request = new GoogleChatCredentialNoticeRequest(
            RequestId: stableRequestId,
            RecipientChatUserResourceName: "users/999888777",
            KnownDirectMessageSpaceName: "spaces/DM1",
            RecipientDisplayName: "Carlo Mendoza",
            ServiceName: "Canva Pro",
            AccountIdentifier: "design@eduquest.org",
            AccessRole: "Editor",
            ExpiresAtUtc: DateTimeOffset.UtcNow.AddMinutes(15),
            PortalReleasePath: "/access/credential-releases/r1");

        var attempt1 = await client.SendCredentialReleaseNoticeAsync(request, CancellationToken.None);
        var attempt2 = await client.SendCredentialReleaseNoticeAsync(request, CancellationToken.None);

        Assert.Equal(GoogleChatDeliveryOutcome.TransientFailure, attempt1.Outcome);
        Assert.True(attempt1.IsRetryable);
        Assert.Equal(GoogleChatDeliveryOutcome.Delivered, attempt2.Outcome);
        Assert.Equal(2, httpHandler.RequestedUris.Count);
        Assert.Contains($"requestId={stableRequestId:D}", httpHandler.RequestedUris[0].Query);
        Assert.Contains($"requestId={stableRequestId:D}", httpHandler.RequestedUris[1].Query);

        var now = DateTimeOffset.UtcNow;
        var notif = Notification.Create(
            DeduplicationKey.Create("test:cred-release:1"),
            "RULE-CREDENTIAL-RELEASE",
            NotificationTriggerType.CredentialReleaseIssued,
            NotificationSeverity.Info,
            "*",
            "Credential Ready",
            "Retrieve in EduQuest.",
            nameof(CredentialRelease),
            "r1",
            "/access/credential-releases/r1",
            now);

        notif.RecordDeliveryAttempt(NotificationDelivery.CreateFailedExternal(
            notif.Id, NotificationDelivery.GoogleChatChannel, 1, stableRequestId,
            attempt1.ErrorCode!, attempt1.SafeErrorMessage, attempt1.SpaceName, now));
        notif.RecordDeliveryAttempt(NotificationDelivery.CreateDeliveredExternal(
            notif.Id, NotificationDelivery.GoogleChatChannel, 2, stableRequestId,
            attempt2.MessageResourceName!, attempt2.SpaceName, now.AddSeconds(10)));

        Assert.Equal(3, notif.Deliveries.Count);
        Assert.Contains(notif.Deliveries, d => d.Channel == "InApp" && d.Status == DeliveryChannelStatus.Delivered);
        Assert.Contains(notif.Deliveries, d => d.Channel == "GoogleChat" && d.AttemptNumber == 1 && d.Status == DeliveryChannelStatus.Failed && d.ExternalRequestId == stableRequestId);
        Assert.Contains(notif.Deliveries, d => d.Channel == "GoogleChat" && d.AttemptNumber == 2 && d.Status == DeliveryChannelStatus.Delivered && d.ExternalRequestId == stableRequestId);
    }
}
