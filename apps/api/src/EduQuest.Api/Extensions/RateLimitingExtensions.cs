using System.Globalization;
using System.Threading.RateLimiting;
using EduQuest.Infrastructure.Observability;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace EduQuest.Api.Extensions;

public sealed class EdgeRateLimitingOptions
{
    public const string SectionName = "Security:RateLimiting";

    public bool IsEnabled { get; set; } = true;
    public int WindowSeconds { get; set; } = 60;
    public int AuthStrictPermitLimit { get; set; } = 20;
    public int CredentialRedeemPermitLimit { get; set; } = 15;
    public int GoogleChatWritePermitLimit { get; set; } = 30;
}

public static class RateLimitingExtensions
{
    public const string AuthStrictPolicy = "auth-strict";
    public const string CredentialRedeemPolicy = "credential-redeem";
    public const string GoogleChatWritePolicy = "gchat-write";

    public static IServiceCollection AddEduQuestRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<EdgeRateLimitingOptions>(
            configuration.GetSection(EdgeRateLimitingOptions.SectionName));

        services.AddRateLimiter(limiterOptions =>
        {
            limiterOptions.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            limiterOptions.AddPolicy(AuthStrictPolicy, context =>
                CreateFixedWindowPartition(context, o => o.AuthStrictPermitLimit));

            limiterOptions.AddPolicy(CredentialRedeemPolicy, context =>
                CreateFixedWindowPartition(context, o => o.CredentialRedeemPermitLimit));

            limiterOptions.AddPolicy(GoogleChatWritePolicy, context =>
                CreateFixedWindowPartition(context, o => o.GoogleChatWritePermitLimit));

            limiterOptions.OnRejected = async (rejectedContext, ct) =>
            {
                var httpContext = rejectedContext.HttpContext;
                var retryAfterSeconds = rejectedContext.Lease.TryGetMetadata(
                    MetadataName.RetryAfter,
                    out var retryAfter)
                    ? Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds))
                    : 60;

                httpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                httpContext.Response.Headers.RetryAfter = retryAfterSeconds.ToString(CultureInfo.InvariantCulture);
                httpContext.Response.ContentType = "application/problem+json";

                var correlationId = httpContext.Response.Headers[CorrelationIdMiddleware.HeaderName].FirstOrDefault()
                    ?? httpContext.TraceIdentifier;

                var problem = new ProblemDetails
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Title = "Too Many Requests",
                    Detail = "Rate limit exceeded for this endpoint. Wait before retrying.",
                    Instance = httpContext.Request.Path.Value
                };
                problem.Extensions["errorCode"] = "RATE_LIMIT_EXCEEDED";
                problem.Extensions["correlationId"] = correlationId;
                problem.Extensions["retryAfterSeconds"] = retryAfterSeconds;

                await httpContext.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json", ct);
            };
        });

        return services;
    }

    private static RateLimitPartition<string> CreateFixedWindowPartition(
        HttpContext httpContext,
        Func<EdgeRateLimitingOptions, int> permitSelector)
    {
        var opts = httpContext.RequestServices
            .GetRequiredService<IOptions<EdgeRateLimitingOptions>>()
            .Value;

        if (!opts.IsEnabled)
        {
            return RateLimitPartition.GetNoLimiter("disabled");
        }

        var clientKey = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var permitLimit = Math.Max(1, permitSelector(opts));
        var window = TimeSpan.FromSeconds(Math.Clamp(opts.WindowSeconds, 1, 3600));

        return RateLimitPartition.GetFixedWindowLimiter(
            clientKey,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = window,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0,
                AutoReplenishment = true
            });
    }
}
