using EduQuest.Application.Features.Billing.PurchaseRequests;
using EduQuest.Infrastructure.ZohoExpense;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.BackgroundWorkers;

/// <summary>Plans due purchase requests and sends them. Does nothing until Zoho sending is switched on.</summary>
public sealed class PurchaseRequestSchedulerWorker(
    PurchaseRequestPlanner planner,
    PurchaseRequestStore store,
    ZohoPurchaseRequestSender sender,
    IOptions<ZohoExpenseOptions> options,
    TimeProvider timeProvider,
    ILogger<PurchaseRequestSchedulerWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled) return;

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(options.Value.SweepIntervalSeconds));
        do
        {
            try { await RunSweepAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError(ex, "Unhandled exception during the purchase request sweep."); }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    public async Task<int> RunSweepAsync(CancellationToken ct = default)
    {
        if (!options.Value.Enabled) return 0;

        var today = PurchaseRequestReadiness.TodayInManila(timeProvider);
        await planner.PlanDueAsync(today, ct);
        var ids = await store.ListClaimableAsync(ct);
        foreach (var id in ids)
        {
            try { await sender.SendAsync(id, today, ct); }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                // The saved lease expires, then the next sweep looks this one up again.
                logger.LogError(ex, "Purchase request {PurchaseRequestId} could not be processed.", id);
            }
        }

        return ids.Count;
    }
}
