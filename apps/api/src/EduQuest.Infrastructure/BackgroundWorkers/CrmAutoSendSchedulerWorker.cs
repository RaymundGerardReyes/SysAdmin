using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Domain.Reporting.CrmDistribution;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EduQuest.Infrastructure.BackgroundWorkers;

/// <summary>
/// Polls active CRM Intelligence auto-send schedules using IServiceScopeFactory + PeriodicTimer,
/// computes the next DST-safe IANA timezone occurrence, and enqueues an outbox dispatch event.
/// </summary>
public sealed class CrmAutoSendSchedulerWorker(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<CrmAutoSendSchedulerWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await EvaluateDueSchedulesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unhandled exception while evaluating CRM auto-send schedules.");
            }
        }
    }

    public async Task<int> EvaluateDueSchedulesAsync(CancellationToken ct = default)
    {
        using var scope = scopeFactory.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<ICrmDistributionRepository>();
        var utcNow = timeProvider.GetUtcNow();

        var due = await repository.ClaimDueSchedulesAsync(utcNow, batchSize: 20, ct);
        if (due.Count == 0) return 0;

        foreach (var schedule in due)
        {
            var scheduledFor = schedule.NextRunAtUtc ?? utcNow;
            var nextRun = CrmScheduleTimeCalculator.ComputeNextRunUtc(
                schedule.Cadence,
                schedule.DaysOfWeekMask,
                schedule.LocalSendTime,
                schedule.IanaTimeZone,
                schedule.EffectiveFromDate,
                schedule.EffectiveUntilDate,
                utcNow.AddSeconds(1));

            schedule.MarkDueDispatched(scheduledFor, nextRun, utcNow);
        }

        await repository.SaveChangesAsync(ct);
        logger.LogInformation("Queued {Count} due CRM auto-send schedule(s) into outbox.", due.Count);
        return due.Count;
    }
}
