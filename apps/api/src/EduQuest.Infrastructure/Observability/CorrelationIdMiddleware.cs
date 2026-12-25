using System.Diagnostics;
using System.Text.RegularExpressions;
using EduQuest.Application.Abstractions.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace EduQuest.Infrastructure.Observability;

public sealed partial class CorrelationIdMiddleware(
    RequestDelegate next,
    ILogger<CorrelationIdMiddleware> logger)
{
    public const string HeaderName = "X-Correlation-Id";

    [GeneratedRegex("^[A-Za-z0-9._-]{8,64}$", RegexOptions.Compiled | RegexOptions.CultureInvariant)]
    private static partial Regex ValidCorrelationIdRegex();

    public async Task InvokeAsync(HttpContext context, ICurrentActorContextAccessor actorContextAccessor)
    {
        var incoming = context.Request.Headers[HeaderName].FirstOrDefault();
        var correlationId = !string.IsNullOrWhiteSpace(incoming) && ValidCorrelationIdRegex().IsMatch(incoming)
            ? incoming
            : Guid.CreateVersion7().ToString("N");

        context.TraceIdentifier = correlationId;
        actorContextAccessor.SetCorrelationId(correlationId);

        Activity.Current?.SetTag("correlation.id", correlationId);
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId }))
        {
            await next(context);
        }
    }
}
