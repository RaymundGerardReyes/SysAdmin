using EduQuest.Domain.Reporting.CrmDistribution;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.BackgroundWorkers;

public sealed class OperationalRetentionOptions
{
    public const string SectionName = "Maintenance:Retention";

    public bool IsEnabled { get; set; } = true;
    public int SweepIntervalMinutes { get; set; } = 360;
    public int SessionRetentionDays { get; set; } = 30;
    public int IdempotencyRetentionDays { get; set; } = 14;
    public int ProcessedOutboxRetentionDays { get; set; } = 30;

    public TimeSpan EffectiveSweepInterval =>
        TimeSpan.FromMinutes(Math.Clamp(SweepIntervalMinutes, 5, 10_080));

    public int EffectiveSessionRetentionDays => Math.Max(1, SessionRetentionDays);
    public int EffectiveIdempotencyRetentionDays => Math.Max(1, IdempotencyRetentionDays);
    public int EffectiveProcessedOutboxRetentionDays => Math.Max(1, ProcessedOutboxRetentionDays);
}

public sealed record OperationalRetentionSweepResult(
    int PrunedSessions,
    int PrunedIdempotencyRecords,
    int PrunedOutboxMessages);

/// <summary>
/// Periodically prunes expired/revoked sessions, aged idempotency records, and successfully processed
/// outbox messages while preserving append-only ledgers (audit_events, payments) and dead-lettered outbox rows.
/// </summary>
public sealed class OperationalRetentionWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<OperationalRetentionOptions> options,
    TimeProvider timeProvider,
    ILogger<OperationalRetentionWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var opts = options.Value;
        if (!opts.IsEnabled)
        {
            logger.LogInformation("OperationalRetentionWorker is disabled via configuration.");
            return;
        }

        using var timer = new PeriodicTimer(opts.EffectiveSweepInterval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await RunRetentionSweepAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unhandled exception during OperationalRetentionWorker sweep.");
            }
        }
    }

    public async Task<OperationalRetentionSweepResult> RunRetentionSweepAsync(CancellationToken ct = default)
    {
        var opts = options.Value;
        var utcNow = timeProvider.GetUtcNow();
        var sessionCutoff = utcNow.AddDays(-opts.EffectiveSessionRetentionDays);
        var idempotencyCutoff = utcNow.AddDays(-opts.EffectiveIdempotencyRetentionDays);
        var outboxCutoff = utcNow.AddDays(-opts.EffectiveProcessedOutboxRetentionDays);

        using var scope = scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<EduQuestDbContext>();

        var prunedSessions = await dbContext.ApplicationSessions
            .Where(s =>
                (s.RevokedAtUtc != null && s.RevokedAtUtc < sessionCutoff) ||
                s.ExpiresAtUtc < sessionCutoff)
            .ExecuteDeleteAsync(ct);

        var prunedIdempotency = await dbContext.IdempotencyRecords
            .Where(r =>
                (r.CompletedAtUtc != null && r.CompletedAtUtc < idempotencyCutoff) ||
                (r.CompletedAtUtc == null && r.LeaseExpiresAtUtc < idempotencyCutoff))
            .ExecuteDeleteAsync(ct);

        var prunedOutbox = await dbContext.OutboxMessages
            .Where(m =>
                m.ProcessedAtUtc != null &&
                m.DeadLetteredAtUtc == null &&
                m.ProcessedAtUtc < outboxCutoff)
            .ExecuteDeleteAsync(ct);

        await dbContext.CrmReportDeliveries
            .Where(d => d.PayloadPrunedAtUtc == null && d.ExpiresAtUtc < utcNow)
            .ExecuteUpdateAsync(s => s
                .SetProperty(d => d.PrimaryFileBytes, (byte[]?)null)
                .SetProperty(d => d.AdditionalArtifactsJson, (string?)null)
                .SetProperty(d => d.PayloadPrunedAtUtc, utcNow)
                .SetProperty(d => d.DeliveryStatus, CrmDeliveryStatus.Expired), ct);

        if (prunedSessions > 0 || prunedIdempotency > 0 || prunedOutbox > 0)
        {
            logger.LogInformation(
                "Operational retention sweep completed: pruned {Sessions} sessions, {Idempotency} idempotency records, and {Outbox} processed outbox messages.",
                prunedSessions,
                prunedIdempotency,
                prunedOutbox);
        }

        return new OperationalRetentionSweepResult(prunedSessions, prunedIdempotency, prunedOutbox);
    }
}
