using EduQuest.Domain.Access.Credentials;
using EduQuest.Domain.Notifications.Deliveries;

namespace EduQuest.Application.Abstractions.Persistence;

public sealed record CredentialReleaseNotificationSummaryDto(
    string Channel,
    string Status,
    int AttemptNumber,
    string? ErrorCode,
    string? SafeErrorMessage,
    string? ExternalMessageId,
    DateTimeOffset AttemptedAtUtc);

public sealed record CredentialReleaseStatusDto(
    Guid ReleaseId,
    Guid AccessAssignmentId,
    Guid ServiceId,
    string ServiceName,
    Guid ServiceAccountId,
    string AccountIdentifier,
    string ServiceAccountDisplayLabel,
    bool IsSharedAccount,
    bool HasCredentialVaultRef,
    Guid RecipientEmployeeId,
    string RecipientEmployeeBusinessId,
    string RecipientEmployeeFullName,
    string AccessRole,
    string LifecycleStatus,
    string IssuedByActorId,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset? ConsumedAtUtc,
    DateTimeOffset? RevokedAtUtc,
    string? RevocationReason,
    bool CanCurrentActorRedeem,
    CredentialReleaseNotificationSummaryDto? LatestChatDelivery);

public sealed record EmployeeChatIdentityDto(
    Guid Id,
    Guid EmployeeId,
    string GoogleChatUserResourceName,
    string? DirectMessageSpaceName,
    string ResolutionSource,
    DateTimeOffset VerifiedAtUtc,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc);

public interface ICredentialReleaseRepository
{
    Task<CredentialRelease?> GetByIdAsync(Guid releaseId, CancellationToken ct);
    Task<CredentialRelease?> GetByIdNoTrackingAsync(Guid releaseId, CancellationToken ct);
    Task<CredentialReleaseStatusDto?> GetStatusByIdAsync(
        Guid releaseId,
        Guid? currentActorLinkedEmployeeId,
        DateTimeOffset utcNow,
        CancellationToken ct);
    Task<IReadOnlyList<CredentialReleaseStatusDto>> ListByAssignmentAsync(
        Guid assignmentId,
        Guid? currentActorLinkedEmployeeId,
        DateTimeOffset utcNow,
        CancellationToken ct);
    Task AddAsync(CredentialRelease release, CancellationToken ct);

    /// <summary>
    /// Atomic PostgreSQL conditional UPDATE claiming a one-time release.
    /// Returns true ONLY for the single winner across concurrent redemption attempts.
    /// </summary>
    Task<bool> TryClaimForRedemptionAsync(
        Guid releaseId,
        Guid recipientEmployeeId,
        string actorId,
        DateTimeOffset utcNow,
        CancellationToken ct);

    Task<int> RevokePendingByAssignmentAsync(
        Guid assignmentId,
        string reason,
        string actorId,
        DateTimeOffset utcNow,
        CancellationToken ct);

    Task<int> RevokePendingByServiceAccountAsync(
        Guid serviceAccountId,
        string? excludeVaultRefUri,
        string reason,
        string actorId,
        DateTimeOffset utcNow,
        CancellationToken ct);

    Task<bool> UserHasPermissionAsync(Guid applicationUserId, string permissionCode, CancellationToken ct);
}

public interface IEmployeeChatIdentityRepository
{
    Task<EmployeeChatIdentity?> GetByEmployeeIdAsync(Guid employeeId, CancellationToken ct);
    Task<Guid?> FindEmployeeIdByWorkEmailAsync(string workEmail, CancellationToken ct);
    Task AddAsync(EmployeeChatIdentity identity, CancellationToken ct);
}
