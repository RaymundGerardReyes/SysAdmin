using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Core.Employees;
using EduQuest.Domain.Notifications.Deliveries;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Notifications;

public sealed class EmployeeChatIdentityRepository(EduQuestDbContext dbContext) : IEmployeeChatIdentityRepository
{
    public Task<EmployeeChatIdentity?> GetByEmployeeIdAsync(Guid employeeId, CancellationToken ct) =>
        dbContext.EmployeeChatIdentities.FirstOrDefaultAsync(x => x.EmployeeId == employeeId, ct);

    public async Task<Guid?> FindEmployeeIdByWorkEmailAsync(string workEmail, CancellationToken ct)
    {
        var normalized = EmailAddress.Create(workEmail);
        return await dbContext.Employees.AsNoTracking()
            .Where(e => e.WorkEmail == normalized)
            .Select(e => (Guid?)e.Id)
            .FirstOrDefaultAsync(ct);
    }

    public Task AddAsync(EmployeeChatIdentity identity, CancellationToken ct) =>
        dbContext.EmployeeChatIdentities.AddAsync(identity, ct).AsTask();
}
