using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Access.Assignments;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Access;

public sealed class AccessAssignmentRepository(EduQuestDbContext dbContext) : IAccessAssignmentRepository
{
    public Task<AccessAssignment?> GetByIdAsync(Guid id, CancellationToken ct) =>
        dbContext.AccessAssignments.FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<bool> ExistsActiveAssignmentAsync(Guid serviceAccountId, Guid employeeId, CancellationToken ct) =>
        dbContext.AccessAssignments.AsNoTracking()
            .AnyAsync(a =>
                a.ServiceAccountId == serviceAccountId &&
                a.EmployeeId == employeeId &&
                a.Status != EmployeeAccessStatus.Removed,
                ct);

    public Task<int> CountActiveByAccountAsync(Guid serviceAccountId, CancellationToken ct) =>
        dbContext.AccessAssignments.AsNoTracking()
            .CountAsync(a =>
                a.ServiceAccountId == serviceAccountId &&
                a.Status != EmployeeAccessStatus.Removed,
                ct);

    public async Task<IReadOnlyList<ServiceEmployeeAccessItemDto>> GetEmployeesByServiceAsync(
        Guid serviceId,
        EmployeeAccessStatus? status,
        CancellationToken ct)
    {
        var query = dbContext.AccessAssignments.AsNoTracking().Where(a => a.ServiceId == serviceId);
        if (status.HasValue)
            query = query.Where(a => a.Status == status.Value);

        return await (
            from a in query
            join acc in dbContext.ServiceAccounts.AsNoTracking() on a.ServiceAccountId equals acc.Id
            join emp in dbContext.Employees.AsNoTracking() on a.EmployeeId equals emp.Id
            orderby emp.Name.DerivedFullName, a.GrantedAtUtc
            select new ServiceEmployeeAccessItemDto(
                a.Id,
                a.ServiceId,
                a.ServiceAccountId,
                acc.AccountIdentifier.Value,
                acc.IsSharedAccount,
                a.EmployeeId,
                emp.BusinessId.Value,
                emp.Name.DerivedFullName,
                a.AccessRole,
                a.Status.ToString(),
                a.GrantedAtUtc,
                a.RowVersion,
                acc.ExternalStatus.ToString()))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<EmployeeServiceAccessItemDto>> GetServicesByEmployeeAsync(
        Guid employeeId,
        EmployeeAccessStatus? status,
        CancellationToken ct)
    {
        var query = dbContext.AccessAssignments.AsNoTracking().Where(a => a.EmployeeId == employeeId);
        if (status.HasValue)
            query = query.Where(a => a.Status == status.Value);

        return await (
            from a in query
            join svc in dbContext.Services.AsNoTracking() on a.ServiceId equals svc.Id
            join acc in dbContext.ServiceAccounts.AsNoTracking() on a.ServiceAccountId equals acc.Id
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
    }

    public Task AddAsync(AccessAssignment assignment, CancellationToken ct) =>
        dbContext.AccessAssignments.AddAsync(assignment, ct).AsTask();
}
