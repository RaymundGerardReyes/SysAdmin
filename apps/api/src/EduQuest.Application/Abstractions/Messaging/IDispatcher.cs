using EduQuest.Domain.Common;

namespace EduQuest.Application.Abstractions.Messaging;

public interface ICommandDispatcher
{
    Task<Result<TResponse>> SendAsync<TResponse>(
        IControlledCommand<TResponse> command,
        CancellationToken ct = default);
}

public interface IQueryDispatcher
{
    Task<Result<TResponse>> QueryAsync<TResponse>(
        IQuery<TResponse> query,
        CancellationToken ct = default);
}
