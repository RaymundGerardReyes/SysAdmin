using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using Microsoft.Extensions.Logging;

namespace EduQuest.Application.Behaviors;

public sealed class TransactionalAuditBehavior<TCommand, TResponse>(
    IUnitOfWork unitOfWork,
    IAuditTrailWriter auditTrailWriter,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider,
    ILogger<TransactionalAuditBehavior<TCommand, TResponse>> logger)
    : ICommandBehavior<TCommand, TResponse>
    where TCommand : IControlledCommand<TResponse>
{
    public async Task<Result<TResponse>> HandleAsync(
        TCommand command,
        PipelineDelegate<TResponse> next,
        CancellationToken ct)
    {
        var auditContext = new CommandAuditContext(
            CommandName: command.CommandName,
            IdempotencyKey: NormalizeKey(command.IdempotencyKey),
            AuditReason: command.AuditReason,
            TargetEntityType: command.TargetEntityType,
            TargetEntityId: command.TargetEntityId,
            ActorId: actorContext.ActorId,
            ActorType: actorContext.ActorType,
            CorrelationId: actorContext.CorrelationId,
            ClientIpAddress: actorContext.ClientIpAddress,
            OccurredAtUtc: timeProvider.GetUtcNow());

        try
        {
            var result = await unitOfWork.ExecuteInTransactionAsync(
                async token =>
                {
                    // Stage 9 (OptimisticConcurrencyBehavior) executes handler + domain SaveChangesAsync.
                    var innerResult = await next();

                    if (innerResult.IsFailure)
                    {
                        return (innerResult, ShouldCommit: false);
                    }

                    // Persist AuditEvent + AuditChange / RecordVersion atomically in the same transaction.
                    await auditTrailWriter.StageSuccessAuditAsync(auditContext, token);
                    await unitOfWork.SaveChangesAsync(token);

                    return (innerResult, ShouldCommit: true);
                },
                ct);

            if (result.IsFailure)
            {
                await TryRecordFailureAuditAsync(
                    auditContext,
                    result.Error.Type == ErrorType.Forbidden ? "Denied" : "Failed",
                    result.Error.Code,
                    result.Error.Message);
            }

            return result;
        }
        catch (DomainException ex)
        {
            await TryRecordFailureAuditAsync(auditContext, "Failed", ex.Code, ex.Message);
            throw;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            await TryRecordFailureAuditAsync(auditContext, "Failed", "UNHANDLED_EXCEPTION", ex.GetType().Name);
            throw;
        }
    }

    private static string NormalizeKey(string? k) =>
        string.IsNullOrWhiteSpace(k) ? string.Empty : (k.Trim() is { Length: > 128 } s ? s[..128] : k.Trim());

    private async Task TryRecordFailureAuditAsync(
        CommandAuditContext context,
        string status,
        string errorCode,
        string errorMessage)
    {
        try
        {
            await auditTrailWriter.RecordFailureAuditAsync(
                context,
                status,
                errorCode,
                errorMessage,
                CancellationToken.None);
        }
        catch (Exception auditEx)
        {
            // Never mask the original business/domain error if secondary failure-audit persistence fails.
            logger.LogError(
                auditEx,
                "Failed to persist out-of-band failure audit for {CommandName} (CorrelationId={CorrelationId})",
                context.CommandName,
                context.CorrelationId);
        }
    }
}
