using EduQuest.Domain.Common;

namespace EduQuest.Application.Abstractions.Messaging;

public interface IControlledCommandHandler<in TCommand, TResponse>
    where TCommand : IControlledCommand<TResponse>
{
    Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken ct);
}
