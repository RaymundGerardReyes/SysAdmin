using System.Text.Json;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Core.Employees;
using EduQuest.Domain.Identity.Users;
using EduQuest.Infrastructure.Persistence.Context;
using EduQuest.Infrastructure.Persistence.Interceptors;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EduQuest.Infrastructure.Persistence.Outbox;

public interface IOutboxEventHandler
{
    string EventTypeFullName { get; }
    Task HandleAsync(string payloadJson, string correlationId, CancellationToken ct);
}

public sealed class OutboxProcessor(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<OutboxProcessor> logger)
{
    private const int MaxAttempts = 5;

    public async Task<int> ProcessNextBatchAsync(int batchSize = 25, CancellationToken ct = default)
    {
        var utcNow = timeProvider.GetUtcNow();
        using var batchScope = scopeFactory.CreateScope();
        var outboxRepository = batchScope.ServiceProvider.GetRequiredService<IOutboxRepository>();
        var batch = await outboxRepository.ClaimPendingBatchAsync(batchSize, utcNow, ct);
        if (batch.Count == 0)
        {
            return 0;
        }

        foreach (var item in batch)
        {
            try
            {
                // Discover matching handler implementation types first, then run each handler in its own isolated DI scope
                // so DbContext ChangeTracker state never bleeds across cross-context consumers.
                Type[] matchingHandlerTypes;
                using (var discoveryScope = scopeFactory.CreateScope())
                {
                    matchingHandlerTypes = discoveryScope.ServiceProvider
                        .GetServices<IOutboxEventHandler>()
                        .Where(h => string.Equals(h.EventTypeFullName, item.EventType, StringComparison.Ordinal))
                        .Select(h => h.GetType())
                        .ToArray();
                }

                if (matchingHandlerTypes.Length == 0)
                {
                    logger.LogDebug(
                        "Outbox message {OutboxId} ({EventType}) has no registered IOutboxEventHandler subscribers (CorrelationId={CorrelationId})",
                        item.Id,
                        item.EventType,
                        item.CorrelationId);
                }

                foreach (var handlerType in matchingHandlerTypes)
                {
                    using var handlerScope = scopeFactory.CreateScope();
                    var actorAccessor = handlerScope.ServiceProvider.GetService<ICurrentActorContextAccessor>();
                    if (actorAccessor is not null)
                    {
                        if (!string.IsNullOrWhiteSpace(item.CorrelationId))
                        {
                            actorAccessor.SetCorrelationId(item.CorrelationId);
                        }

                        actorAccessor.SetAuthenticatedActor(new AuthenticatedActorSnapshot(
                            ActorId: "system:outbox",
                            ActorType: "SystemWorker",
                            SessionId: null,
                            ClientIpAddress: null,
                            Roles: ["System"],
                            Permissions: ["*"]));
                    }

                    var handler = handlerScope.ServiceProvider
                        .GetServices<IOutboxEventHandler>()
                        .First(h => h.GetType() == handlerType);

                    await handler.HandleAsync(item.PayloadJson, item.CorrelationId, ct);
                }

                await outboxRepository.MarkProcessedAsync(item.Id, timeProvider.GetUtcNow(), ct);
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Outbox message {OutboxId} ({EventType}) failed on attempt {Attempt} (CorrelationId={CorrelationId})",
                    item.Id,
                    item.EventType,
                    item.AttemptCount,
                    item.CorrelationId);

                var now = timeProvider.GetUtcNow();
                var isDeadLetter = item.AttemptCount >= MaxAttempts;
                DateTimeOffset? nextAttempt = isDeadLetter
                    ? null
                    : now.AddSeconds(Math.Pow(2, item.AttemptCount) * 5);

                await outboxRepository.MarkRetryOrDeadLetterAsync(
                    item.Id,
                    item.AttemptCount,
                    SecretRedactionSanitizer.Scrub($"{ex.GetType().Name}: {ex.Message}") ?? ex.GetType().Name,
                    nextAttempt,
                    deadLetteredAtUtc: isDeadLetter ? now : null,
                    CancellationToken.None);
            }
        }

        return batch.Count;
    }
}

public sealed class OutboxDispatchWorker(
    OutboxProcessor processor,
    ILogger<OutboxDispatchWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(3));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await processor.ProcessNextBatchAsync(batchSize: 25, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Unhandled exception during OutboxDispatchWorker polling loop.");
            }
        }
    }
}

/// <summary>
/// Cross-context consumer bridging Core -> Identity via outbox.outbox_messages.
/// Updates ApplicationUser.EmploymentStanding and immediately revokes active sessions on employee termination/offboarding.
/// </summary>
public sealed class EmployeeStatusChangedOutboxHandler(
    EduQuestDbContext dbContext,
    TimeProvider timeProvider,
    ILogger<EmployeeStatusChangedOutboxHandler> logger)
    : IOutboxEventHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public string EventTypeFullName => typeof(EmployeeStatusChangedDomainEvent).FullName!;

    public async Task HandleAsync(string payloadJson, string correlationId, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<EmployeeStatusChangedDomainEvent>(payloadJson, JsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize EmployeeStatusChangedDomainEvent.");

        var linkedUsers = await dbContext.ApplicationUsers
            .Include(u => u.Sessions)
            .Where(u => u.LinkedEmployeeId == evt.EmployeeId)
            .ToListAsync(ct);

        if (linkedUsers.Count == 0)
        {
            return;
        }

        var standing = Enum.TryParse<EmploymentStatus>(evt.NewStatus, ignoreCase: true, out var status)
            ? status switch
            {
                EmploymentStatus.Active or EmploymentStatus.Probationary => LinkedEmploymentStanding.Active,
                EmploymentStatus.OnLeave => LinkedEmploymentStanding.OnLeave,
                _ => LinkedEmploymentStanding.Terminated
            }
            : LinkedEmploymentStanding.Terminated;

        var utcNow = timeProvider.GetUtcNow();

        foreach (var user in linkedUsers)
        {
            user.UpdateEmploymentStanding(standing);

            if (evt.RequiresOffboardingReview || standing == LinkedEmploymentStanding.Terminated)
            {
                var revoked = user.RevokeAllSessions(
                    $"Auto-offboarding triggered by Employee '{evt.EmployeeBusinessId}' transition to '{evt.NewStatus}'.",
                    actorId: "system:outbox-offboarding",
                    utcNow);

                logger.LogWarning(
                    "Offboarding sync updated user {UserBusinessId} standing={Standing} and revoked {Revoked} active sessions (CorrelationId={CorrelationId})",
                    user.BusinessId.Value,
                    standing,
                    revoked,
                    correlationId);
            }
        }

        await dbContext.SaveChangesAsync(ct);
    }
}
