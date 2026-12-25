using EduQuest.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Extensions;

public static class ResultHttpExtensions
{
    extension<T>(Result<T> result)
    {
        public IResult ToHttpResult(
            string correlationId,
            Func<T, IResult>? onSuccess = null)
        {
            if (result.IsSuccess)
            {
                return onSuccess is not null
                    ? onSuccess(result.Value)
                    : Results.Ok(result.Value);
            }

            return result.Error.ToProblemResult(correlationId);
        }
    }

    extension(Error error)
    {
        public IResult ToProblemResult(string correlationId)
        {
            var (statusCode, title) = error.Type switch
            {
                ErrorType.Validation => (StatusCodes.Status400BadRequest, "Validation Failed"),
                ErrorType.Unauthorized => (StatusCodes.Status401Unauthorized, "Unauthorized"),
                ErrorType.Forbidden => (StatusCodes.Status403Forbidden, "Forbidden"),
                ErrorType.NotFound => (StatusCodes.Status404NotFound, "Resource Not Found"),
                ErrorType.Conflict => (StatusCodes.Status409Conflict, "Conflict"),
                ErrorType.BusinessRule => (StatusCodes.Status422UnprocessableEntity, "Business Rule Violation"),
                ErrorType.PreconditionFailed => (StatusCodes.Status412PreconditionFailed, "Precondition Failed"),
                _ => (StatusCodes.Status500InternalServerError, "Internal Server Error")
            };

            var extensions = new Dictionary<string, object?>
            {
                ["errorCode"] = error.Code,
                ["correlationId"] = correlationId
            };

            if (error.FieldErrors is { Count: > 0 })
            {
                extensions["errors"] = error.FieldErrors;
            }

            return Results.Problem(
                statusCode: statusCode,
                title: title,
                detail: error.Message,
                type: $"https://eduquest.internal/errors/{error.Code.ToLowerInvariant()}",
                extensions: extensions);
        }
    }
}
