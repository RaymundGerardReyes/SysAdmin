using System.Text;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Access.Assignments;
using EduQuest.Domain.Core.Employees;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Core;

public sealed class EmployeeRepository(EduQuestDbContext dbContext) : IEmployeeRepository
{
    public Task<Employee?> GetByIdAsync(Guid id, CancellationToken ct) =>
        dbContext.Employees.FirstOrDefaultAsync(e => e.Id == id, ct);

    public Task<bool> ExistsByBusinessIdAsync(EmployeeBusinessId businessId, CancellationToken ct) =>
        dbContext.Employees.AsNoTracking().AnyAsync(e => e.BusinessId == businessId, ct);

    public async Task<IReadOnlyList<DuplicatePersonCandidate>> FindDuplicateCandidatesAsync(
        EmailAddress email,
        string duplicateBlockingKey,
        Guid? excludedEmployeeId,
        CancellationToken ct)
    {
        var query = dbContext.Employees.AsNoTracking()
            .Where(e => e.WorkEmail == email || e.Name.DuplicateBlockingKey == duplicateBlockingKey);

        if (excludedEmployeeId.HasValue)
        {
            query = query.Where(e => e.Id != excludedEmployeeId.Value);
        }

        return await query
            .Select(e => new DuplicatePersonCandidate(
                e.Id,
                e.BusinessId.Value,
                e.Name.DerivedFullName,
                e.WorkEmail.Value,
                e.Name.DuplicateBlockingKey,
                e.Status))
            .ToArrayAsync(ct);
    }

    public async Task<CursorPage<EmployeeListItemDto>> ListAsync(
        Guid? departmentId,
        EmploymentStatus? status,
        DuplicateReviewStatus? duplicateStatus,
        string? searchTerm,
        string? cursor,
        int limit,
        CancellationToken ct)
    {
        var query = dbContext.Employees.AsNoTracking().AsQueryable();

        if (departmentId.HasValue)
            query = query.Where(e => e.DepartmentId == departmentId.Value);
        if (status.HasValue)
            query = query.Where(e => e.Status == status.Value);
        if (duplicateStatus.HasValue)
            query = query.Where(e => e.DuplicateReviewStatus == duplicateStatus.Value);
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var pattern = $"%{searchTerm.Trim()}%";
            query = query.Where(e =>
                EF.Functions.ILike(e.Name.DerivedFullName, pattern) ||
                EF.Functions.ILike(e.JobTitle, pattern));
        }

        if (TryDecodeCursor(cursor, out var cursorName, out var cursorId))
        {
            query = query.Where(e =>
                string.Compare(e.Name.DerivedFullName, cursorName) > 0 ||
                (e.Name.DerivedFullName == cursorName && e.Id.CompareTo(cursorId) > 0));
        }

        var rows = await (
            from e in query
            join d in dbContext.Departments.AsNoTracking() on e.DepartmentId equals d.Id
            orderby e.Name.DerivedFullName, e.Id
            select new EmployeeListItemDto(
                e.Id,
                e.BusinessId.Value,
                e.Name.DerivedFullName,
                e.WorkEmail.Value,
                e.DepartmentId,
                d.Name,
                e.JobTitle,
                e.Status.ToString(),
                e.DuplicateReviewStatus.ToString(),
                e.RowVersion))
            .Take(limit + 1)
            .ToListAsync(ct);

        var hasMore = rows.Count > limit;
        var items = hasMore ? rows.Take(limit).ToArray() : rows.ToArray();
        var nextCursor = hasMore && items.Length > 0
            ? EncodeCursor(items[^1].DerivedFullName, items[^1].Id)
            : null;

        return new CursorPage<EmployeeListItemDto>(items, nextCursor, hasMore);
    }

    public async Task<Employee360ProfileDto?> GetEmployee360ProfileAsync(
        Guid employeeId,
        DateTimeOffset utcNow,
        CancellationToken ct)
    {
        var coreRow = await (
            from e in dbContext.Employees.AsNoTracking()
            join d in dbContext.Departments.AsNoTracking() on e.DepartmentId equals d.Id
            where e.Id == employeeId
            select new { Employee = e, Department = d })
            .FirstOrDefaultAsync(ct);

        if (coreRow is null)
        {
            return null;
        }

        // Cross-context read-only projection by LinkedEmployeeId (zero EF Core navigation coupling)
        var linkedAccount = await (
            from u in dbContext.ApplicationUsers.AsNoTracking()
            where u.LinkedEmployeeId == employeeId
            select new Employee360LinkedAccountDto(
                u.Id,
                u.BusinessId.Value,
                u.NormalizedEmail,
                u.Status.ToString(),
                u.RegistryDesiredStatus.ToString(),
                u.EmploymentStanding.ToString(),
                u.GoogleIdentity != null,
                dbContext.ApplicationSessions.Count(s =>
                    s.ApplicationUserId == u.Id && s.RevokedAtUtc == null && s.ExpiresAtUtc > utcNow)))
            .FirstOrDefaultAsync(ct);

        var emp = coreRow.Employee;
        var dept = coreRow.Department;

        // Cross-context read-only projection of Access entitlements (zero EF navigation coupling)
        var assignments = await (
            from a in dbContext.AccessAssignments.AsNoTracking()
            join svc in dbContext.Services.AsNoTracking() on a.ServiceId equals svc.Id
            join acc in dbContext.ServiceAccounts.AsNoTracking() on a.ServiceAccountId equals acc.Id
            where a.EmployeeId == employeeId && a.Status != EmployeeAccessStatus.Removed
            orderby svc.Name, a.GrantedAtUtc
            select new EmployeeServiceAccessItemDto(
                a.Id,
                a.ServiceId,
                svc.BusinessId.Value,
                svc.Name,
                a.ServiceAccountId,
                acc.AccountIdentifier.Value,
                acc.IsSharedAccount,
                acc.ExternalStatus.ToString(),
                a.AccessRole,
                a.Status.ToString(),
                a.GrantedAtUtc,
                a.RowVersion))
            .ToListAsync(ct);

        var entitlements = new Employee360EntitlementsSummaryDto(
            ActiveAssignmentCount: assignments.Count(x => x.Status == nameof(EmployeeAccessStatus.Active)),
            PendingOffboardingCount: assignments.Count(x => x.Status == nameof(EmployeeAccessStatus.PendingOffboarding)),
            Assignments: assignments);

        return new Employee360ProfileDto(
            Id: emp.Id,
            BusinessId: emp.BusinessId.Value,
            FirstName: emp.Name.FirstName,
            MiddleName: emp.Name.MiddleName,
            LastName: emp.Name.LastName,
            Suffix: emp.Name.Suffix,
            DerivedFullName: emp.Name.DerivedFullName,
            WorkEmail: emp.WorkEmail.Value,
            DepartmentId: dept.Id,
            DepartmentBusinessId: dept.BusinessId.Value,
            DepartmentName: dept.Name,
            IsDepartmentHead: dept.HeadEmployeeId == emp.Id,
            JobTitle: emp.JobTitle,
            Status: emp.Status.ToString(),
            StartDate: emp.StartDate,
            EndDate: emp.EndDate,
            DuplicateReviewStatus: emp.DuplicateReviewStatus.ToString(),
            PotentialDuplicateOfEmployeeId: emp.PotentialDuplicateOfEmployeeId,
            RowVersion: emp.RowVersion,
            LinkedIdentityAccount: linkedAccount,
            Entitlements: entitlements);
    }

    public Task AddAsync(Employee employee, CancellationToken ct) =>
        dbContext.Employees.AddAsync(employee, ct).AsTask();

    private static string EncodeCursor(string name, Guid id) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes($"{name}|{id:N}"))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static bool TryDecodeCursor(string? cursor, out string name, out Guid id)
    {
        name = string.Empty;
        id = default;
        if (string.IsNullOrWhiteSpace(cursor)) return false;

        try
        {
            var padded = cursor.Replace('-', '+').Replace('_', '/');
            padded = (padded.Length % 4) switch { 2 => padded + "==", 3 => padded + "=", _ => padded };
            var parts = Encoding.UTF8.GetString(Convert.FromBase64String(padded)).Split('|');
            if (parts.Length == 2 && Guid.TryParse(parts[1], out id))
            {
                name = parts[0];
                return true;
            }
        }
        catch { }

        return false;
    }
}
