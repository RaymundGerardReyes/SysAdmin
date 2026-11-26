using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Migration.Rehearsals.Commands.ExecuteMigrationRehearsal;
using EduQuest.Application.Features.Migration.Rehearsals.Queries.GetMigrationReconciliationReport;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Migration;

public static class RehearsalEndpoints
{
    public sealed record ExecuteRehearsalRequest(
        string WorkbookId,
        string ContractKey,
        string ManifestHash,
        bool IsDryRun,
        int SourceRowCount,
        int StagedValidCount,
        int QuarantinedExceptionCount,
        int SkippedEmptyCount,
        IReadOnlyList<ProvenanceInputDto>? ProvenanceSample);

    public static RouteGroupBuilder MapMigrationRehearsalEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/migration/rehearsals")
            .WithTags("Migration.Rehearsals");

        group.MapGet("/", async (
            Guid? runId,
            int? limit,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(
                new GetMigrationReconciliationReportQuery(runId, limit ?? 20), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("GetMigrationReconciliationReport")
        .Produces<IReadOnlyList<MigrationReconciliationScorecardDto>>(StatusCodes.Status200OK);

        group.MapPost("/", async (
            [FromBody] ExecuteRehearsalRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new ExecuteMigrationRehearsalCommand(
                    body.WorkbookId,
                    body.ContractKey,
                    body.ManifestHash,
                    body.IsDryRun,
                    body.SourceRowCount,
                    body.StagedValidCount,
                    body.QuarantinedExceptionCount,
                    body.SkippedEmptyCount,
                    body.ProvenanceSample,
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(
                actorContext.CorrelationId,
                created => Results.Created($"/api/v1/migration/rehearsals?runId={created.RunId}", created));
        })
        .WithName("ExecuteMigrationRehearsal")
        .Produces<MigrationReconciliationScorecardDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status412PreconditionFailed);

        return group;
    }
}
