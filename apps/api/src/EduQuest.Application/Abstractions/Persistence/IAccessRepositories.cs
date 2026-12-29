using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Access.Assignments;
using EduQuest.Domain.Access.Services;

namespace EduQuest.Application.Abstractions.Persistence;

public sealed record ServiceDto(
    Guid Id,
    string BusinessId,
    string Name,
    string Category,
    string? ProviderVendor,
    string? PortalUrl,
    string Status,
    string? Notes,
    long RowVersion,
    string CreatedByActorId = "",
    string CreatedByDisplayName = "",
    DateTimeOffset? CreatedAtUtc = null);

public sealed record ServiceAccountDto(
    Guid Id,
    Guid ServiceId,
    string ServiceBusinessId,
    string ServiceName,
    string AccountIdentifier,
    string DisplayLabel,
    bool IsSharedAccount,
    string ExternalStatus,
    string VerificationStatus,
    DateTimeOffset? VerifiedAtUtc,
    int ActiveAssignmentCount,
    long RowVersion,
    DateTimeOffset? PasswordUpdatedAtUtc = null)
{
    public bool HasStoredPassword => PasswordUpdatedAtUtc.HasValue;
}

public sealed record ServiceEmployeeAccessItemDto(
    Guid AssignmentId,
    Guid ServiceId,
    Guid ServiceAccountId,
    string AccountIdentifier,
    bool IsSharedAccount,
    Guid EmployeeId,
    string EmployeeBusinessId,
    string EmployeeFullName,
    string AccessRole,
    string Status,
    DateTimeOffset GrantedAtUtc,
    long RowVersion,
    string ExternalAccountStatus = "Active");

public sealed record EmployeeServiceAccessItemDto(
    Guid AssignmentId,
    Guid ServiceId,
    string ServiceBusinessId,
    string ServiceName,
    Guid ServiceAccountId,
    string AccountIdentifier,
    bool IsSharedAccount,
    string ExternalAccountStatus,
    string AccessRole,
    string Status,
    DateTimeOffset GrantedAtUtc,
    long RowVersion);

public interface IServiceRepository
{
    Task<Service?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<ServiceDto?> GetDtoByIdAsync(Guid id, CancellationToken ct);
    Task<ServiceBusinessId> NextBusinessIdAsync(CancellationToken ct);
    Task<bool> ExistsByBusinessIdAsync(ServiceBusinessId businessId, CancellationToken ct);
    Task<CursorPage<ServiceDto>> ListAsync(
        ServiceStatus? status,
        string? searchTerm,
        string? cursor,
        int limit,
        CancellationToken ct);
    Task AddAsync(Service service, CancellationToken ct);
}

public interface IServiceAccountRepository
{
    Task<ServiceAccount?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<bool> ExistsAsync(Guid serviceId, AccountIdentifier accountIdentifier, CancellationToken ct);
    Task<IReadOnlyList<ServiceAccountDto>> ListByServiceAsync(Guid? serviceId, CancellationToken ct);
    Task AddAsync(ServiceAccount account, CancellationToken ct);
}

public interface IAccessAssignmentRepository
{
    Task<AccessAssignment?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<bool> ExistsActiveAssignmentAsync(Guid serviceAccountId, Guid employeeId, CancellationToken ct);
    Task<int> CountActiveByAccountAsync(Guid serviceAccountId, CancellationToken ct);
    Task<IReadOnlyList<ServiceEmployeeAccessItemDto>> GetEmployeesByServiceAsync(
        Guid serviceId,
        EmployeeAccessStatus? status,
        CancellationToken ct);
    Task<IReadOnlyList<EmployeeServiceAccessItemDto>> GetServicesByEmployeeAsync(
        Guid employeeId,
        EmployeeAccessStatus? status,
        CancellationToken ct);
    Task AddAsync(AccessAssignment assignment, CancellationToken ct);
}
