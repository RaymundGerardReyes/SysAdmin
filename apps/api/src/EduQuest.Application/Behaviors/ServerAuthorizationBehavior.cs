using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Behaviors;

public sealed class ServerAuthorizationCommandBehavior<TCommand, TResponse>(
    IServerAuthorizationService authorizationService)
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
            return Result<TResponse>.Failure(
                Error.Forbidden(
                    decision.DenialCode ?? "AUTHZ_FORBIDDEN",
                    decision.DenialReason ?? "You do not have permission to execute this operation."));
        }

        return await next();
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
