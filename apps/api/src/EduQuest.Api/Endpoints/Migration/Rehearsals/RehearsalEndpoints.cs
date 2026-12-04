using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Application.Features.Migration.Rehearsals.Commands.ExecuteControlledCutover;
using EduQuest.Application.Features.Migration.Rehearsals.Commands.ExecuteMigrationRehearsal;
using EduQuest.Application.Features.Migration.Rehearsals.Queries.GetMigrationReconciliationReport;
using EduQuest.Domain.Common;
using EduQuest.Domain.Migration.Rehearsals;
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

    public sealed record ExecuteControlledCutoverRequest(
        string WorkbookId,
        string ContractKey,
        string ManifestHash,
        string AuditReason);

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

        group.MapPost("/cutover", async (
            [FromBody] ExecuteControlledCutoverRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            IServerAuthorizationService authorizationService,
            ICanonicalMigrationCutoverService cutoverService,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            // Enforce server authorization BEFORE external Google Sheets HTTP pre-fetch
            var auth = await authorizationService.AuthorizeAsync(
                new AuthorizationRequest(
                    "Migration.ExecuteControlledCutover",
                    IsMutation: true,
                    nameof(MigrationRun),
                    body.WorkbookId),
                ct);
            if (!auth.IsAllowed)
            {
                return Result<MigrationReconciliationScorecardDto>.Failure(
                    Error.Forbidden(
                        auth.DenialCode ?? "AUTHZ_FORBIDDEN",
                        auth.DenialReason ?? "You are not authorized to execute a controlled migration cutover."))
                    .ToHttpResult(actorContext.CorrelationId);
            }

            // Pre-fetch immutable workbook snapshot OUTSIDE Stage 8 PostgreSQL UnitOfWork transaction
            var snapshot = await cutoverService.FetchAndHashSnapshotAsync(body.WorkbookId, ct);

            var result = await dispatcher.SendAsync(
                new ExecuteControlledMigrationCutoverCommand(
                    body.WorkbookId,
                    body.ContractKey,
                    body.ManifestHash,
                    body.AuditReason,
                    snapshot,
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(
                actorContext.CorrelationId,
                created => Results.Created($"/api/v1/migration/rehearsals?runId={created.RunId}", created));
        })
        .WithName("ExecuteControlledMigrationCutover")
        .Produces<MigrationReconciliationScorecardDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status412PreconditionFailed);

        return group;
    }
}
