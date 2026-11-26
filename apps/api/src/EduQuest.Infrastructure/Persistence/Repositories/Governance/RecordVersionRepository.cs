using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Governance.SafeRestore;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Governance;

public sealed class RecordVersionRepository(EduQuestDbContext dbContext) : IRecordVersionRepository
{
    public Task<RecordVersion?> GetByIdAsync(Guid versionId, CancellationToken ct) =>
        dbContext.RecordVersions.AsNoTracking().FirstOrDefaultAsync(v => v.Id == versionId, ct);

    public Task<RecordVersion?> GetLatestAsync(string entityType, string entityId, CancellationToken ct) =>
        dbContext.RecordVersions
            .AsNoTracking()
            .Where(v => v.EntityType == entityType && v.EntityId == entityId)
            .OrderByDescending(v => v.VersionNumber)
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<RecordVersion>> ListByEntityAsync(
        string entityType,
        string entityId,
        int limit,
        CancellationToken ct) =>
        await dbContext.RecordVersions
            .AsNoTracking()
            .Where(v => v.EntityType == entityType && v.EntityId == entityId)
            .OrderByDescending(v => v.VersionNumber)
            .Take(limit)
            .ToListAsync(ct);
}
