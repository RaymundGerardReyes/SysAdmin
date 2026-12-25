using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using Microsoft.Extensions.Logging;

namespace EduQuest.Application.Behaviors;

public sealed class ServerAuthorizationCommandBehavior<TCommand, TResponse>(
    IServerAuthorizationService authorizationService,
    IAuditTrailWriter auditTrailWriter,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider,
    ILogger<ServerAuthorizationCommandBehavior<TCommand, TResponse>> logger)
    : ICommandBehavior<TCommand, TResponse>
    where TCommand : IControlledCommand<TResponse>
{
    public async Task<Result<TResponse>> HandleAsync(
        TCommand command,
        PipelineDelegate<TResponse> next,
        CancellationToken ct)
    {
        var decision = await authorizationService.AuthorizeAsync(
            new AuthorizationRequest(
                command.CommandName,
                IsMutation: true,
                command.TargetEntityType,
                command.TargetEntityId),
            ct);

        if (!decision.IsAllowed)
        {
            var denialCode = decision.DenialCode ?? "AUTHZ_FORBIDDEN";
            var denialReason = decision.DenialReason ?? "You do not have permission to execute this operation.";

            await TryRecordDeniedAuditAsync(command, denialCode, denialReason);

            return Result<TResponse>.Failure(Error.Forbidden(denialCode, denialReason));
        }

        return await next();
    }

    private static string NormalizeKey(string? k) =>
        string.IsNullOrWhiteSpace(k) ? string.Empty : (k.Trim() is { Length: > 128 } s ? s[..128] : k.Trim());

    private async Task TryRecordDeniedAuditAsync(TCommand command, string denialCode, string denialReason)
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
            await auditTrailWriter.RecordFailureAuditAsync(
                auditContext,
                "Denied",
                denialCode,
                denialReason,
                CancellationToken.None);
        }
        catch (Exception ex)
        {
            // Never mask the authorization denial if out-of-band audit persistence fails.
            logger.LogError(
                ex,
                "Failed to persist denied-authorization audit for {CommandName} (CorrelationId={CorrelationId})",
                command.CommandName,
                actorContext.CorrelationId);
        }
    }
}

public sealed class ServerAuthorizationQueryBehavior<TQuery, TResponse>(
    IServerAuthorizationService authorizationService)
    : IQueryBehavior<TQuery, TResponse>
    where TQuery : IQuery<TResponse>
{
    public async Task<Result<TResponse>> HandleAsync(
        TQuery query,
        PipelineDelegate<TResponse> next,
        CancellationToken ct)
    {
        var decision = await authorizationService.AuthorizeAsync(
            new AuthorizationRequest(
                query.QueryName,
                IsMutation: false,
                query.TargetEntityType,
                query.TargetEntityId),
            ct);

        if (!decision.IsAllowed)
        {
            return Result<TResponse>.Failure(
                Error.Forbidden(
                    decision.DenialCode ?? "AUTHZ_FORBIDDEN",
                    decision.DenialReason ?? "You do not have permission to access this resource."));
        }

        return await next();
    }
}
