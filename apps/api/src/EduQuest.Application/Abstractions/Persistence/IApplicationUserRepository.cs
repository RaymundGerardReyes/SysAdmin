using EduQuest.Domain.Identity.ExternalAuth;
using EduQuest.Domain.Identity.Users;

namespace EduQuest.Application.Abstractions.Persistence;

public sealed record CurrentSessionDetails(
    Guid SessionId,
    Guid UserId,
    string UserBusinessId,
    string Email,
    string DisplayName,
    string UserStatus,
    DateTimeOffset IssuedAtUtc,
    DateTimeOffset ExpiresAtUtc,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<string> Permissions);

public sealed record ApplicationUserSummaryDto(
    Guid Id,
    string BusinessId,
    string Email,
    string DisplayName,
    string Status,
    string RegistryDesiredStatus,
    string EmploymentStanding,
    Guid? LinkedEmployeeId,
    bool HasGoogleIdentity,
    long RowVersion);

public sealed record ApplicationUserDetailDto(
    Guid Id,
    string BusinessId,
    string Email,
    string DisplayName,
    string Status,
    string RegistryDesiredStatus,
    string EmploymentStanding,
    Guid? LinkedEmployeeId,
    string? CredentialVaultRef,
    bool HasGoogleIdentity,
    IReadOnlyCollection<string> Roles,
    long RowVersion,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc);

public sealed record UserSessionSummaryDto(
    Guid SessionId,
    Guid ApplicationUserId,
    string? ClientIpAddress,
    string? UserAgent,
    DateTimeOffset IssuedAtUtc,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset? RevokedAtUtc,
    string? RevocationReason,
    bool IsActive);

public interface IApplicationUserRepository
{
    Task<ApplicationUser?> GetByIdAsync(Guid userId, CancellationToken ct);
    Task<Guid?> ResolveActorUserIdAsync(string actorId, Guid? sessionId, CancellationToken ct);
    Task<ApplicationUser?> GetByIdWithAuthAndSessionsAsync(Guid userId, CancellationToken ct);
    Task<ApplicationUser?> GetByNormalizedEmailWithAuthAsync(string normalizedEmail, CancellationToken ct);
    Task<ApplicationUser?> GetByGoogleSubjectWithAuthAsync(GoogleSubjectId subjectId, CancellationToken ct);
    Task<bool> IsGoogleSubjectBoundToAnotherUserAsync(GoogleSubjectId subjectId, Guid excludedUserId, CancellationToken ct);
    Task<UserBusinessId> NextBusinessIdAsync(CancellationToken ct);
    Task<bool> ExistsByBusinessIdAsync(UserBusinessId businessId, CancellationToken ct);
    Task<bool> ExistsByNormalizedEmailAsync(string normalizedEmail, Guid? excludeUserId, CancellationToken ct);
    Task<bool> ExistsByLinkedEmployeeIdAsync(Guid employeeId, Guid? excludeUserId, CancellationToken ct);
    Task<CursorPage<ApplicationUserSummaryDto>> ListAsync(
        ApplicationUserStatus? status,
        string? search,
        string? cursor,
        int pageSize,
        CancellationToken ct);
    Task<ApplicationUserDetailDto?> GetDetailByIdAsync(Guid userId, CancellationToken ct);
    Task<IReadOnlyList<UserSessionSummaryDto>> ListSessionsAsync(
        Guid userId,
        bool activeOnly,
        DateTimeOffset utcNow,
        CancellationToken ct);
    Task<bool> RevokeSessionDirectlyAsync(
        Guid sessionId,
        string reason,
        string actorId,
        DateTimeOffset utcNow,
        CancellationToken ct);
    Task<CurrentSessionDetails?> GetActiveSessionDetailsAsync(Guid sessionId, DateTimeOffset utcNow, CancellationToken ct);
    Task AddAsync(ApplicationUser user, CancellationToken ct);
}
