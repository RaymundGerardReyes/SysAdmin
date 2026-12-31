using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Domain.Integrations.ZohoBigin;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.BackgroundWorkers;

/// <summary>
/// Background polling worker for Zoho Bigin GET-only sync.
/// Resolves scoped services via IServiceScopeFactory.CreateScope() and short-circuits when disabled.
/// </summary>
public sealed class ZohoBiginSyncWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<ZohoBigin.ZohoBiginOptions> options,
    TimeProvider timeProvider,
    ILogger<ZohoBiginSyncWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled) return;

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await PollIfDueAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unhandled exception during Zoho Bigin scheduled sync check.");
            }
        }
    }

    private async Task PollIfDueAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
        var conn = await db.ZohoBiginConnections.AsNoTracking()
            .FirstOrDefaultAsync(c => c.ConnectionKey == ZohoBiginConnection.SingletonKey, ct);

        if (conn is null || conn.Status is not (ZohoBiginConnectionStatus.Connected or ZohoBiginConnectionStatus.SyncError))
            return;

        var interval = TimeSpan.FromMinutes(Math.Max(5, options.Value.SyncIntervalMinutes));
        var utcNow = timeProvider.GetUtcNow();
        if (conn.LastActivitySyncAtUtc.HasValue && utcNow - conn.LastActivitySyncAtUtc.Value < interval)
            return;

        var orchestrator = scope.ServiceProvider.GetRequiredService<IZohoBiginSyncOrchestrator>();
        var res = await orchestrator.SyncAsync(fullBackfill: !conn.LastActivitySyncAtUtc.HasValue, ct);
        if (res.IsSuccess)
        {
            logger.LogInformation(
                "Zoho Bigin sync completed: {Calls} GET call(s), {Active} active upserts, {Del} deleted, {Audit} new audit event(s).",
                res.Value.ApiCallsUsed, res.Value.ActiveActivitiesUpserted, res.Value.DeletedRecordsProcessed, res.Value.AuditEventsAppended);
        }
        else
        {
            logger.LogWarning("Zoho Bigin scheduled sync failed ({Code}): {Message}", res.Error.Code, res.Error.Message);
        }
    }
}
