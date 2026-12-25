using System.Net;
using System.Text.Json;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Infrastructure.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace EduQuest.Api.Middleware;

public sealed class CloudflareRealIpAndJwtMiddleware(
    RequestDelegate next,
    ICloudflareAccessJwtValidator jwtValidator,
    IOptions<CloudflareAccessOptions> options,
    IHostEnvironment environment)
{
    public const string CloudflareJwtHeader = "Cf-Access-Jwt-Assertion";
    public const string CloudflareConnectingIpHeader = "CF-Connecting-IP";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly CloudflareAccessOptions _options = options.Value;
    private readonly IPNetwork[] _trustedCidrs = [.. options.Value.TrustedProxyCidrs.Select(IPNetwork.Parse)];
    private readonly IPAddress[] _trustedIps = [.. options.Value.TrustedProxyIps.Select(IPAddress.Parse)];

    public async Task InvokeAsync(
        HttpContext context,
        ICurrentActorContextAccessor actorAccessor,
        ISessionRevocationChecker revocationChecker)
    {
        var clientIp = ResolveTrustedClientIp(context);
        actorAccessor.SetClientIpAddress(clientIp);

        if (IsBypassedRoute(context.Request.Path))
        {
            await next(context);
            return;
        }

        var jwt = context.Request.Headers[CloudflareJwtHeader].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(jwt))
        {
            if (!_options.RequireCloudflareJwt && environment.IsDevelopment())
            {
                var devSessionRaw = context.Request.Headers["X-EduQuest-Session-Id"].FirstOrDefault()
                    ?? context.Request.Cookies["eq_session_id"];
                if (Guid.TryParse(devSessionRaw, out var devSessionId))
                {
                    var devActorId = await revocationChecker.ResolveActorIdForDevelopmentSessionAsync(
                        devSessionId,
                        context.RequestAborted);
                    if (!string.IsNullOrWhiteSpace(devActorId))
                    {
                        actorAccessor.SetAuthenticatedActor(new AuthenticatedActorSnapshot(
                            ActorId: devActorId,
                            ActorType: "ApplicationUser",
                            SessionId: devSessionId,
                            ClientIpAddress: clientIp,
                            Roles: [],
                            Permissions: []));
                    }
                }

                await next(context);
                return;
            }

            await WriteUnauthorizedAsync(context, "CF_JWT_MISSING", "Missing Cloudflare Access assertion header.");
            return;
        }

        var validation = await jwtValidator.ValidateAsync(jwt, context.RequestAborted);
        if (!validation.IsValid || string.IsNullOrWhiteSpace(validation.Subject))
        {
            await WriteUnauthorizedAsync(
                context,
                validation.FailureCode ?? "CF_JWT_INVALID",
                validation.FailureReason ?? "Invalid Cloudflare Access token.");
            return;
        }

        var resolvedSessionId = validation.SessionId;
        if (resolvedSessionId is null)
        {
            var sessionHeader = context.Request.Headers["X-EduQuest-Session-Id"].FirstOrDefault()
                ?? context.Request.Cookies["eq_session_id"];
            if (Guid.TryParse(sessionHeader, out var parsedSessionId))
            {
                resolvedSessionId = parsedSessionId;
            }
        }

        actorAccessor.SetAuthenticatedActor(new AuthenticatedActorSnapshot(
            ActorId: !string.IsNullOrWhiteSpace(validation.Email) ? validation.Email.Trim() : validation.Subject,
            ActorType: "ApplicationUser",
            SessionId: resolvedSessionId,
            ClientIpAddress: clientIp,
            Roles: validation.Roles ?? [],
            Permissions: validation.Permissions ?? []));

        await next(context);
    }

    private string? ResolveTrustedClientIp(HttpContext context)
    {
        var remoteIp = context.Connection.RemoteIpAddress;
        if (remoteIp is null)
        {
            return null;
        }

        var isTrustedHop =
            _trustedIps.Any(ip => ip.Equals(remoteIp)) ||
            _trustedCidrs.Any(cidr => cidr.Contains(remoteIp));

        if (isTrustedHop)
        {
            var cfIpRaw = context.Request.Headers[CloudflareConnectingIpHeader].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(cfIpRaw) && IPAddress.TryParse(cfIpRaw.Trim(), out var parsedCfIp))
            {
                return parsedCfIp.ToString();
            }
        }

        return remoteIp.ToString();
    }

    private bool IsBypassedRoute(PathString path) =>
        path.StartsWithSegments("/health") ||
        ((environment.IsDevelopment() || !_options.RequireCloudflareJwt) && path.StartsWithSegments("/openapi"));

    private static async Task WriteUnauthorizedAsync(HttpContext context, string errorCode, string detail)
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status401Unauthorized,
            Title = "Unauthorized",
            Detail = detail,
            Type = $"https://eduquest.internal/errors/{errorCode.ToLowerInvariant()}",
            Instance = context.Request.Path
        };
        problem.Extensions["errorCode"] = errorCode;
        problem.Extensions["correlationId"] = context.TraceIdentifier;

        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(problem, JsonOptions));
    }
}
