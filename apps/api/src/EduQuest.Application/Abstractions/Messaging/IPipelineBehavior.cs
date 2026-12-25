using EduQuest.Domain.Common;

namespace EduQuest.Application.Abstractions.Messaging;

public delegate Task<Result<TResponse>> PipelineDelegate<TResponse>();

public interface ICommandBehavior<in TCommand, TResponse>
    where TCommand : IControlledCommand<TResponse>
{
    Task<Result<TResponse>> HandleAsync(
        TCommand command,
        PipelineDelegate<TResponse> next,
        CancellationToken ct);
}

public interface IQueryBehavior<in TQuery, TResponse>
    where TQuery : IQuery<TResponse>
{
    Task<Result<TResponse>> HandleAsync(
        TQuery query,
        PipelineDelegate<TResponse> next,
        CancellationToken ct);
}
