using EduQuest.Api.Extensions;
using Npgsql;

namespace EduQuest.Api.Endpoints.Health;

public static class HealthEndpoints
{
    public sealed record HealthStatusResponse(
        string Status,
        string Version,
        string CommitSha,
        string InformationalVersion,
        DateTimeOffset TimestampUtc);

    public static RouteGroupBuilder MapHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/health")
            .WithTags("Health");

        group.MapGet("/live", (TimeProvider timeProvider) =>
        {
            var build = BuildVersionInfo.Current;
            return Results.Ok(new HealthStatusResponse(
                Status: "Healthy",
                Version: build.Version,
                CommitSha: build.CommitSha,
                InformationalVersion: build.InformationalVersion,
                TimestampUtc: timeProvider.GetUtcNow()));
        })
        .WithName("GetHealthLiveness")
        .Produces<HealthStatusResponse>(StatusCodes.Status200OK);

        group.MapGet("/ready", async (
            NpgsqlDataSource dataSource,
            TimeProvider timeProvider,
            ILoggerFactory loggerFactory,
            CancellationToken ct) =>
        {
            var build = BuildVersionInfo.Current;

            try
            {
                using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeoutCts.CancelAfter(TimeSpan.FromSeconds(3));

                await using var cmd = dataSource.CreateCommand("SELECT 1;");
                _ = await cmd.ExecuteScalarAsync(timeoutCts.Token);

                return Results.Ok(new HealthStatusResponse(
                    Status: "Ready",
                    Version: build.Version,
                    CommitSha: build.CommitSha,
                    InformationalVersion: build.InformationalVersion,
                    TimestampUtc: timeProvider.GetUtcNow()));
            }
            catch (Exception ex)
            {
                // Never expose PostgreSQL errors or connection metadata to callers.
                loggerFactory.CreateLogger("HealthReadiness")
                    .LogError(ex, "Readiness check failed while probing PostgreSQL.");

                return Results.Problem(
                    statusCode: StatusCodes.Status503ServiceUnavailable,
                    title: "Service Unavailable",
                    detail: "One or more backing dependencies are unavailable.");
            }
        })
        .WithName("GetHealthReadiness")
        .Produces<HealthStatusResponse>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        return group;
    }
}
