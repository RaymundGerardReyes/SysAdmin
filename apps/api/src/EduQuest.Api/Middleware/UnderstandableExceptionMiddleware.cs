using System.Text.Json;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Middleware;

public sealed class UnderstandableExceptionMiddleware(
    RequestDelegate next,
    ILogger<UnderstandableExceptionMiddleware> logger)
{
    private static readonly JsonSerializerOptions ProblemJsonOptions = new(JsonSerializerDefaults.Web);

    public async Task InvokeAsync(HttpContext context, ICurrentActorContext actorContext)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
            }
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, actorContext.CorrelationId, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, string correlationId, Exception ex)
    {
        var effectiveCorrelationId = string.IsNullOrWhiteSpace(correlationId)
            ? context.TraceIdentifier
            : correlationId;

        var (statusCode, errorCode, title, detail, logAsError) = ex switch
        {
            BadHttpRequestException => (
                StatusCodes.Status400BadRequest,
                "BAD_HTTP_REQUEST",
                "Bad Request",
                "The HTTP request payload or query parameters are malformed.",
                false),

            ValidationException => (
                StatusCodes.Status400BadRequest,
                "VALIDATION_FAILED",
                "Validation Failed",
                "One or more validation errors occurred.",
                false),

            DomainException domainEx => (
                StatusCodes.Status422UnprocessableEntity,
                domainEx.Code,
                "Business Rule Violation",
                domainEx.Message,
                false),

            OptimisticConcurrencyException => (
                StatusCodes.Status409Conflict,
                "OPTIMISTIC_CONCURRENCY_CONFLICT",
                "Conflict",
                "The record was modified by another actor. Reload the latest version and retry.",
                false),

            UnauthorizedAccessException => (
                StatusCodes.Status403Forbidden,
                "AUTHZ_FORBIDDEN",
                "Forbidden",
                "You do not have permission to perform this action.",
                false),

            _ => (
                StatusCodes.Status500InternalServerError,
                "INTERNAL_SERVER_ERROR",
                "Internal Server Error",
                "An unexpected error occurred. Reference the correlation ID when contacting support.",
                true)
        };

        if (logAsError)
        {
            logger.LogError(
                ex,
                "Unhandled exception on {Method} {Path} (CorrelationId={CorrelationId})",
                context.Request.Method,
                context.Request.Path,
                effectiveCorrelationId);
        }
        else
        {
            logger.LogWarning(
                "Controlled exception {ErrorCode} on {Method} {Path} (CorrelationId={CorrelationId})",
                errorCode,
                context.Request.Method,
                context.Request.Path,
                effectiveCorrelationId);
        }

        if (context.Response.HasStarted)
        {
            return;
        }

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Type = $"https://eduquest.internal/errors/{errorCode.ToLowerInvariant()}",
            Instance = context.Request.Path
        };
        problem.Extensions["errorCode"] = errorCode;
        problem.Extensions["correlationId"] = effectiveCorrelationId;
        if (ex is ValidationException validationEx)
        {
            problem.Extensions["errors"] = validationEx.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());
        }

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(problem, ProblemJsonOptions));
    }
}
