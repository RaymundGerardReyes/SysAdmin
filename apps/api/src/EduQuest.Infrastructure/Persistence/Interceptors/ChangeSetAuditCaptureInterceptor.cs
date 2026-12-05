using EduQuest.Infrastructure.Persistence.Context;
using EduQuest.Infrastructure.Persistence.Governance;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace EduQuest.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Captures entity diffs and RecordVersion snapshots after AuditableEntityInterceptor and
/// OptimisticConcurrencyInterceptor have stamped timestamps, actor IDs, and post-save RowVersion.
/// </summary>
public sealed class ChangeSetAuditCaptureInterceptor(ChangeSetAuditCollector auditCollector)
    : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        if (eventData.Context is EduQuestDbContext dbContext)
            auditCollector.CapturePendingChanges(dbContext);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is EduQuestDbContext dbContext)
            auditCollector.CapturePendingChanges(dbContext);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
