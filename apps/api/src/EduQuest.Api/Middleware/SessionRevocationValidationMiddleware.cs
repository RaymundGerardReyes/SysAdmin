using System.Text.Json;
using EduQuest.Application.Abstractions.Security;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Middleware;

public sealed class SessionRevocationValidationMiddleware(
    RequestDelegate next,
    IHostEnvironment environment)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task InvokeAsync(
        HttpContext context,
        ICurrentActorContext actorContext,
        ICurrentActorContextAccessor actorAccessor,
        ISessionRevocationChecker revocationChecker)
    {
        if (IsExemptFromSessionCheck(context.Request.Path) || !actorContext.IsAuthenticated)
        {
            await next(context);
            return;
        }

        var check = await revocationChecker.CheckAsync(
            actorContext.ActorId,
            actorContext.SessionId,
            context.RequestAborted);

        if (!check.IsActive)
        {
            var errorCode = check.RevocationCode ?? "SESSION_REVOKED";
            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Session Revoked",
                Detail = check.RevocationReason ?? "Your session has been revoked or your account is disabled.",
                Type = $"https://eduquest.internal/errors/{errorCode.ToLowerInvariant()}",
                Instance = context.Request.Path
            };
            problem.Extensions["errorCode"] = errorCode;
            problem.Extensions["correlationId"] = actorContext.CorrelationId;

            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(problem, JsonOptions));
            return;
        }

        if ((check.Roles is { Count: > 0 }) || (check.Permissions is { Count: > 0 }))
        {
            var mergedRoles = actorContext.Roles
                .Concat(check.Roles ?? [])
                .Where(r => !string.IsNullOrWhiteSpace(r))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            var mergedPermissions = actorContext.Permissions
                .Concat(check.Permissions ?? [])
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Distinct(StringComparer.Ordinal)
                .ToArray();

            actorAccessor.SetAuthenticatedActor(new AuthenticatedActorSnapshot(
                ActorId: actorContext.ActorId,
                ActorType: actorContext.ActorType,
                SessionId: actorContext.SessionId,
                ClientIpAddress: actorContext.ClientIpAddress,
                Roles: mergedRoles,
                Permissions: mergedPermissions));
        }

        await next(context);
    }

    private bool IsExemptFromSessionCheck(PathString path) =>
        path.StartsWithSegments("/health") ||
        path.StartsWithSegments("/api/v1/auth/google") ||
        (environment.IsDevelopment() && path.StartsWithSegments("/openapi"));
}
