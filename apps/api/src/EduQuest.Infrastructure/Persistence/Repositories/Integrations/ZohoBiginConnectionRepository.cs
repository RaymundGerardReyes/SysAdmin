using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Domain.Integrations.ZohoBigin;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Integrations;

public sealed class ZohoBiginConnectionRepository(EduQuestDbContext dbContext) : IZohoBiginConnectionRepository
{
    public Task<ZohoBiginConnection?> GetSingletonAsync(CancellationToken ct) =>
        dbContext.ZohoBiginConnections
            .FirstOrDefaultAsync(c => c.ConnectionKey == ZohoBiginConnection.SingletonKey, ct);

    public async Task AddAsync(ZohoBiginConnection connection, CancellationToken ct) =>
        await dbContext.ZohoBiginConnections.AddAsync(connection, ct);

    public async Task<ZohoBiginCacheCountsDto> GetCacheCountsAsync(CancellationToken ct)
    {
        var tasks = await dbContext.ZohoBiginActivitySnapshots.AsNoTracking()
            .CountAsync(x => x.Module == "Tasks" && !x.IsDeleted, ct);
        var events = await dbContext.ZohoBiginActivitySnapshots.AsNoTracking()
            .CountAsync(x => x.Module == "Events" && !x.IsDeleted, ct);
        var calls = await dbContext.ZohoBiginActivitySnapshots.AsNoTracking()
            .CountAsync(x => x.Module == "Calls" && !x.IsDeleted, ct);
        var notes = await dbContext.ZohoBiginActivitySnapshots.AsNoTracking()
            .CountAsync(x => x.Module == "Notes" && !x.IsDeleted, ct);
        var audit = await dbContext.ZohoBiginAuditEvents.AsNoTracking().CountAsync(ct);
        var pipelines = await dbContext.ZohoBiginParentCacheRecords.AsNoTracking()
            .CountAsync(x => x.EntityKind == "Pipelines", ct);
        var contacts = await dbContext.ZohoBiginParentCacheRecords.AsNoTracking()
            .CountAsync(x => x.EntityKind == "Contacts", ct);

        return new ZohoBiginCacheCountsDto(tasks, events, calls, notes, audit, pipelines, contacts);
    }
}
