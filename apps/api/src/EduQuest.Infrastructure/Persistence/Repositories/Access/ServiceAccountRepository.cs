using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Access.Assignments;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Access;

public sealed class ServiceAccountRepository(EduQuestDbContext dbContext) : IServiceAccountRepository
{
    public Task<ServiceAccount?> GetByIdAsync(Guid id, CancellationToken ct) =>
        dbContext.ServiceAccounts.FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<bool> ExistsAsync(Guid serviceId, AccountIdentifier accountIdentifier, CancellationToken ct) =>
        dbContext.ServiceAccounts.AsNoTracking()
            .AnyAsync(a => a.ServiceId == serviceId && a.AccountIdentifier == accountIdentifier, ct);

    public async Task<IReadOnlyList<ServiceAccountDto>> ListByServiceAsync(Guid? serviceId, CancellationToken ct) =>
        await (
            from a in dbContext.ServiceAccounts.AsNoTracking()
            join s in dbContext.Services.AsNoTracking() on a.ServiceId equals s.Id
            where !serviceId.HasValue || a.ServiceId == serviceId.Value
            orderby s.Name, a.DisplayLabel, a.Id
            select new ServiceAccountDto(
                a.Id,
                a.ServiceId,
                s.BusinessId.Value,
                s.Name,
                a.AccountIdentifier.Value,
                a.DisplayLabel,
                a.IsSharedAccount,
                a.ExternalStatus.ToString(),
                a.VerificationStatus.ToString(),
                a.VerifiedAtUtc,
                dbContext.AccessAssignments.Count(x =>
                    x.ServiceAccountId == a.Id && x.Status != EmployeeAccessStatus.Removed),
                a.RowVersion,
                dbContext.ServiceAccountPasswords
                    .Where(p => p.Id == a.Id)
                    .Select(p => (DateTimeOffset?)p.UpdatedAtUtc)
                    .FirstOrDefault()))
            .ToListAsync(ct);

    public Task AddAsync(ServiceAccount account, CancellationToken ct) =>
        dbContext.ServiceAccounts.AddAsync(account, ct).AsTask();
}
