using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Behaviors;

public sealed class OptimisticConcurrencyBehavior<TCommand, TResponse>(
    IUnitOfWork unitOfWork)
    : ICommandBehavior<TCommand, TResponse>
    where TCommand : IControlledCommand<TResponse>
{
    public async Task<Result<TResponse>> HandleAsync(
        TCommand command,
        PipelineDelegate<TResponse> next,
        CancellationToken ct)
    {
        try
        {
            var result = await next();

            if (result.IsFailure)
            {
                return result;
            }

            await unitOfWork.SaveChangesAsync(ct);
            return result;
        }
        catch (OptimisticConcurrencyException ex)
        {
            var entityDescriptor = string.IsNullOrWhiteSpace(ex.EntityType)
                ? "record"
                : ex.EntityType;

            return Result<TResponse>.Failure(
                Error.Conflict(
                    "OPTIMISTIC_CONCURRENCY_CONFLICT",
                    $"The {entityDescriptor} was modified by another actor. Reload the latest version and retry."));
        }
    }
}
