using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Access.Assignments;
using EduQuest.Domain.Access.Credentials;
using EduQuest.Domain.Identity.Users;
using EduQuest.Domain.Notifications.Deliveries;
using EduQuest.Infrastructure.GoogleChat;

namespace EduQuest.Integration.Tests.Access;

internal sealed class FakeLifecycleActorContext(string actorId = "admin@eduquest.org") : ICurrentActorContext
{
    public bool IsAuthenticated => true;
    public string ActorId => actorId;
    public string ActorType => "User";
    public Guid? SessionId => Guid.CreateVersion7();
    public string CorrelationId => "test-corr";
    public string? ClientIpAddress => "127.0.0.1";
    public IReadOnlyCollection<string> Roles => ["ITOPS"];
    public IReadOnlyCollection<string> Permissions => ["*"];
}

internal sealed class FakeAccessAssignmentRepository(AccessAssignment? assignment) : IAccessAssignmentRepository
{
    public Task<AccessAssignment?> GetByIdAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(assignment is not null && assignment.Id == id ? assignment : null);
    public Task<bool> ExistsActiveAssignmentAsync(Guid serviceAccountId, Guid employeeId, CancellationToken ct) => Task.FromResult(false);
    public Task<int> CountActiveByAccountAsync(Guid serviceAccountId, CancellationToken ct) => Task.FromResult(0);
    public Task<IReadOnlyList<ServiceEmployeeAccessItemDto>> GetEmployeesByServiceAsync(Guid serviceId, EmployeeAccessStatus? status, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ServiceEmployeeAccessItemDto>>([]);
    public Task<IReadOnlyList<EmployeeServiceAccessItemDto>> GetServicesByEmployeeAsync(Guid employeeId, EmployeeAccessStatus? status, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<EmployeeServiceAccessItemDto>>([]);
    public Task AddAsync(AccessAssignment a, CancellationToken ct) => Task.CompletedTask;
}

internal sealed class FakeServiceAccountRepository(ServiceAccount? account) : IServiceAccountRepository
{
    public Task<ServiceAccount?> GetByIdAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(account is not null && account.Id == id ? account : null);
    public Task<bool> ExistsAsync(Guid serviceId, AccountIdentifier accountIdentifier, CancellationToken ct) => Task.FromResult(false);
    public Task<IReadOnlyList<ServiceAccountDto>> ListByServiceAsync(Guid? serviceId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ServiceAccountDto>>([]);
    public Task AddAsync(ServiceAccount a, CancellationToken ct) => Task.CompletedTask;
}

internal sealed class FakeAccountPasswordVault : IAccountPasswordVault
{
    public Task<CredentialVaultReference> StoreAsync(Guid serviceAccountId, string password, CancellationToken ct) =>
        Task.FromResult(CredentialVaultReference.ForStoredPassword(serviceAccountId, Guid.CreateVersion7()));
    public Task<string> ReadAsync(Guid serviceAccountId, CredentialVaultReference expectedVersion, CancellationToken ct) =>
        throw new NotSupportedException();
    public Task RemoveAsync(Guid serviceAccountId, CancellationToken ct) => Task.CompletedTask;
}

internal sealed class RecordingCredentialReleaseRepository(CredentialRelease? stored = null) : ICredentialReleaseRepository
{
    public Guid? RevokedAssignmentId { get; private set; }
    public Guid? RevokedServiceAccountId { get; private set; }
    public string? ExcludedVaultRefUri { get; private set; }
    public string? RevocationReasonCaptured { get; private set; }

    public Task<CredentialRelease?> GetByIdAsync(Guid releaseId, CancellationToken ct) =>
        Task.FromResult(stored is not null && stored.Id == releaseId ? stored : null);
    public Task<CredentialRelease?> GetByIdNoTrackingAsync(Guid releaseId, CancellationToken ct) =>
        Task.FromResult(stored is not null && stored.Id == releaseId ? stored : null);
    public Task<CredentialReleaseStatusDto?> GetStatusByIdAsync(Guid releaseId, Guid? currentActorLinkedEmployeeId, DateTimeOffset utcNow, CancellationToken ct) =>
        Task.FromResult<CredentialReleaseStatusDto?>(null);
    public Task<IReadOnlyList<CredentialReleaseStatusDto>> ListByAssignmentAsync(Guid assignmentId, Guid? currentActorLinkedEmployeeId, DateTimeOffset utcNow, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<CredentialReleaseStatusDto>>([]);
    public Task AddAsync(CredentialRelease release, CancellationToken ct) => Task.CompletedTask;
    public Task<bool> TryClaimForRedemptionAsync(Guid releaseId, Guid recipientEmployeeId, string actorId, DateTimeOffset utcNow, CancellationToken ct) =>
        Task.FromResult(false);
    public Task<bool> UserHasPermissionAsync(Guid applicationUserId, string permissionCode, CancellationToken ct) =>
        Task.FromResult(false);

    public Task<int> RevokePendingByAssignmentAsync(Guid assignmentId, string reason, string actorId, DateTimeOffset utcNow, CancellationToken ct)
    {
        RevokedAssignmentId = assignmentId;
        RevocationReasonCaptured = reason;
        return Task.FromResult(1);
    }

    public Task<int> RevokePendingByServiceAccountAsync(Guid serviceAccountId, string? excludeVaultRefUri, string reason, string actorId, DateTimeOffset utcNow, CancellationToken ct)
    {
        RevokedServiceAccountId = serviceAccountId;
        ExcludedVaultRefUri = excludeVaultRefUri;
        RevocationReasonCaptured = reason;
        return Task.FromResult(1);
    }
}

internal sealed class InMemoryChatIdentityRepository(Guid? knownEmployeeId, string knownEmail) : IEmployeeChatIdentityRepository
{
    public EmployeeChatIdentity? Stored { get; private set; }

    public Task<EmployeeChatIdentity?> GetByEmployeeIdAsync(Guid employeeId, CancellationToken ct) =>
        Task.FromResult(Stored is not null && Stored.EmployeeId == employeeId ? Stored : null);

    public Task<Guid?> FindEmployeeIdByWorkEmailAsync(string workEmail, CancellationToken ct) =>
        Task.FromResult(string.Equals(workEmail.Trim(), knownEmail, StringComparison.OrdinalIgnoreCase) ? knownEmployeeId : null);

    public Task AddAsync(EmployeeChatIdentity identity, CancellationToken ct)
    {
        Stored = identity;
        return Task.CompletedTask;
    }
}

internal sealed class StubChatTokenProvider : IGoogleChatAccessTokenProvider
{
    public Task<string> AcquireBotAccessTokenAsync(GoogleChatOptions cfg, CancellationToken ct) =>
        Task.FromResult("stub-token");
}

internal sealed class SequenceHttpHandler(Func<HttpRequestMessage, int, HttpResponseMessage> responder) : HttpMessageHandler
{
    public List<Uri> RequestedUris { get; } = [];
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        RequestedUris.Add(request.RequestUri!);
        return Task.FromResult(responder(request, RequestedUris.Count));
    }
}
