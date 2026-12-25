using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Behaviors;

public sealed class UnderstandableValidationCommandBehavior<TCommand, TResponse>(
    IEnumerable<IValidator<TCommand>> validators)
    : ICommandBehavior<TCommand, TResponse>
    where TCommand : IControlledCommand<TResponse>
{
    public async Task<Result<TResponse>> HandleAsync(
        TCommand command,
        PipelineDelegate<TResponse> next,
        CancellationToken ct)
    {
        var error = await ValidationHelper.ValidateAsync(command, validators, ct);
        return error is not null
            ? Result<TResponse>.Failure(error)
            : await next();
    }
}

public sealed class UnderstandableValidationQueryBehavior<TQuery, TResponse>(
    IEnumerable<IValidator<TQuery>> validators)
    : IQueryBehavior<TQuery, TResponse>
    where TQuery : IQuery<TResponse>
{
    public async Task<Result<TResponse>> HandleAsync(
        TQuery query,
        PipelineDelegate<TResponse> next,
        CancellationToken ct)
    {
        var error = await ValidationHelper.ValidateAsync(query, validators, ct);
        return error is not null
            ? Result<TResponse>.Failure(error)
            : await next();
    }
}

internal static class ValidationHelper
{
    public static async Task<Error?> ValidateAsync<TRequest>(
        TRequest request,
        IEnumerable<IValidator<TRequest>> validators,
        CancellationToken ct)
    {
        var validatorArray = validators as IValidator<TRequest>[] ?? [.. validators];
        if (validatorArray.Length == 0)
        {
            return null;
        }

        var context = new ValidationContext<TRequest>(request);
        var results = await Task.WhenAll(validatorArray.Select(v => v.ValidateAsync(context, ct)));

        var fieldErrors = results
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .GroupBy(f => string.IsNullOrWhiteSpace(f.PropertyName) ? "_general" : f.PropertyName)
            .ToDictionary(
                g => g.Key,
                g => g.Select(f => f.ErrorMessage).Distinct().ToArray(),
                StringComparer.Ordinal);

        return fieldErrors.Count == 0
            ? null
            : Error.Validation(
                "VALIDATION_FAILED",
                "One or more input fields failed validation. Please review the highlighted fields.",
                fieldErrors);
    }
}
