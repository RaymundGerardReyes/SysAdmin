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

public interface IApplicationUserRepository
{
    Task<ApplicationUser?> GetByIdWithAuthAndSessionsAsync(Guid userId, CancellationToken ct);
    Task<ApplicationUser?> GetByNormalizedEmailWithAuthAsync(string normalizedEmail, CancellationToken ct);
    Task<ApplicationUser?> GetByGoogleSubjectWithAuthAsync(GoogleSubjectId subjectId, CancellationToken ct);
    Task<bool> IsGoogleSubjectBoundToAnotherUserAsync(GoogleSubjectId subjectId, Guid excludedUserId, CancellationToken ct);
    Task<CurrentSessionDetails?> GetActiveSessionDetailsAsync(Guid sessionId, DateTimeOffset utcNow, CancellationToken ct);
    Task AddAsync(ApplicationUser user, CancellationToken ct);
}
