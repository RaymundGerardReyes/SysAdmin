using EduQuest.Domain.Core.Departments;
using EduQuest.Domain.Core.Employees;

namespace EduQuest.Application.Abstractions.Persistence;

public sealed record DepartmentDto(
    Guid Id,
    string BusinessId,
    string Name,
    string? Description,
    string Status,
    Guid? ParentDepartmentId,
    Guid? HeadEmployeeId,
    string? HeadEmployeeName,
    long RowVersion,
    string CreatedByActorId = "",
    string CreatedByDisplayName = "",
    DateTimeOffset? CreatedAtUtc = null);

public sealed record EmployeeListItemDto(
    Guid Id,
    string BusinessId,
    string DerivedFullName,
    string WorkEmail,
    Guid DepartmentId,
    string DepartmentName,
    string JobTitle,
    string Status,
    string DuplicateReviewStatus,
    long RowVersion,
    string CreatedByActorId = "",
    string CreatedByDisplayName = "",
    DateTimeOffset? CreatedAtUtc = null);

public sealed record Employee360LinkedAccountDto(
    Guid ApplicationUserId,
    string UserBusinessId,
    string NormalizedEmail,
    string UserStatus,
    string RegistryDesiredStatus,
    string EmploymentStanding,
    bool HasGoogleIdentityBound,
    int ActiveSessionCount);

public sealed record Employee360EntitlementsSummaryDto(
    int ActiveAssignmentCount,
    int PendingOffboardingCount,
    IReadOnlyList<EmployeeServiceAccessItemDto> Assignments);

public sealed record Employee360ProfileDto(
    Guid Id,
    string BusinessId,
    string FirstName,
    string? MiddleName,
    string LastName,
    string? Suffix,
    string DerivedFullName,
    string WorkEmail,
    Guid DepartmentId,
    string DepartmentBusinessId,
    string DepartmentName,
    bool IsDepartmentHead,
    string JobTitle,
    string Status,
    DateOnly StartDate,
    DateOnly? EndDate,
    string DuplicateReviewStatus,
    Guid? PotentialDuplicateOfEmployeeId,
    long RowVersion,
    Employee360LinkedAccountDto? LinkedIdentityAccount,
    Employee360EntitlementsSummaryDto? Entitlements = null);

public interface IDepartmentRepository
{
    Task<Department?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<DepartmentBusinessId> NextBusinessIdAsync(CancellationToken ct);
    Task<bool> ExistsByBusinessIdAsync(DepartmentBusinessId businessId, CancellationToken ct);
    Task<DepartmentDto?> GetDetailByIdAsync(Guid id, CancellationToken ct);
    Task<CursorPage<DepartmentDto>> ListAsync(
        DepartmentStatus? status,
        string? searchTerm,
        string? cursor,
        int limit,
        CancellationToken ct);
    Task AddAsync(Department department, CancellationToken ct);
}

public interface IEmployeeRepository
{
    Task<Employee?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<EmployeeBusinessId> NextBusinessIdAsync(CancellationToken ct);
    Task<bool> ExistsByBusinessIdAsync(EmployeeBusinessId businessId, CancellationToken ct);
    Task<IReadOnlyList<DuplicatePersonCandidate>> FindDuplicateCandidatesAsync(
        EmailAddress email,
        string duplicateBlockingKey,
        Guid? excludedEmployeeId,
        CancellationToken ct);
    Task<CursorPage<EmployeeListItemDto>> ListAsync(
        Guid? departmentId,
        EmploymentStatus? status,
        DuplicateReviewStatus? duplicateStatus,
        string? searchTerm,
        string? cursor,
        int limit,
        CancellationToken ct);
    Task<Employee360ProfileDto?> GetEmployee360ProfileAsync(Guid employeeId, DateTimeOffset utcNow, CancellationToken ct);
    Task AddAsync(Employee employee, CancellationToken ct);
}
