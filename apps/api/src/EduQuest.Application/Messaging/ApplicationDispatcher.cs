using System.Collections.Concurrent;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Domain.Common;
using Microsoft.Extensions.DependencyInjection;

namespace EduQuest.Application.Messaging;

public sealed class ApplicationDispatcher(IServiceProvider serviceProvider)
    : ICommandDispatcher, IQueryDispatcher
{
    private static readonly ConcurrentDictionary<(Type Request, Type Response), object> CommandExecutors = new();
    private static readonly ConcurrentDictionary<(Type Request, Type Response), object> QueryExecutors = new();

    public Task<Result<TResponse>> SendAsync<TResponse>(
        IControlledCommand<TResponse> command,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var commandType = command.GetType();
        var executor = (CommandExecutor<TResponse>)CommandExecutors.GetOrAdd(
            (commandType, typeof(TResponse)),
            static k =>
            {
                var wrapperType = typeof(CommandExecutorImpl<,>).MakeGenericType(k.Request, k.Response);
                return Activator.CreateInstance(wrapperType)
                    ?? throw new InvalidOperationException($"Failed to create command executor for {k.Request.FullName}.");
            });

        return executor.ExecuteAsync(command, serviceProvider, ct);
    }

    public Task<Result<TResponse>> QueryAsync<TResponse>(
        IQuery<TResponse> query,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var queryType = query.GetType();
        var executor = (QueryExecutor<TResponse>)QueryExecutors.GetOrAdd(
            (queryType, typeof(TResponse)),
            static k =>
            {
                var wrapperType = typeof(QueryExecutorImpl<,>).MakeGenericType(k.Request, k.Response);
                return Activator.CreateInstance(wrapperType)
                    ?? throw new InvalidOperationException($"Failed to create query executor for {k.Request.FullName}.");
            });

        return executor.ExecuteAsync(query, serviceProvider, ct);
    }

    private abstract class CommandExecutor<TResponse>
    {
        public abstract Task<Result<TResponse>> ExecuteAsync(
            object command,
            IServiceProvider sp,
            CancellationToken ct);
    }

    private sealed class CommandExecutorImpl<TCommand, TResponse> : CommandExecutor<TResponse>
        where TCommand : IControlledCommand<TResponse>
    {
        public override Task<Result<TResponse>> ExecuteAsync(
            object command,
            IServiceProvider sp,
            CancellationToken ct)
        {
            var typedCommand = (TCommand)command;
            var handler = sp.GetRequiredService<IControlledCommandHandler<TCommand, TResponse>>();
            var behaviors = sp.GetServices<ICommandBehavior<TCommand, TResponse>>().ToArray();

            PipelineDelegate<TResponse> pipeline = () => handler.HandleAsync(typedCommand, ct);

            for (var i = behaviors.Length - 1; i >= 0; i--)
            {
                var behavior = behaviors[i];
                var next = pipeline;
                pipeline = () => behavior.HandleAsync(typedCommand, next, ct);
            }

            return pipeline();
        }
    }

    private abstract class QueryExecutor<TResponse>
    {
        public abstract Task<Result<TResponse>> ExecuteAsync(
            object query,
            IServiceProvider sp,
            CancellationToken ct);
    }

    private sealed class QueryExecutorImpl<TQuery, TResponse> : QueryExecutor<TResponse>
        where TQuery : IQuery<TResponse>
    {
        public override Task<Result<TResponse>> ExecuteAsync(
            object query,
            IServiceProvider sp,
            CancellationToken ct)
        {
            var typedQuery = (TQuery)query;
            var handler = sp.GetRequiredService<IQueryHandler<TQuery, TResponse>>();
            var behaviors = sp.GetServices<IQueryBehavior<TQuery, TResponse>>().ToArray();

            PipelineDelegate<TResponse> pipeline = () => handler.HandleAsync(typedQuery, ct);

            for (var i = behaviors.Length - 1; i >= 0; i--)
            {
                var behavior = behaviors[i];
                var next = pipeline;
                pipeline = () => behavior.HandleAsync(typedQuery, next, ct);
            }

            return pipeline();
        }
    }
}
