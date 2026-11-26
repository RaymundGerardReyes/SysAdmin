using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Migration.Contracts.Commands.ExecuteContractSafetyGate;
using EduQuest.Application.Features.Migration.Contracts.Commands.RunWorkbookInventory;
using EduQuest.Application.Features.Migration.Quality.Commands.RunDataQualityProfiler;
using EduQuest.Domain.Migration.Quality;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Migration;

public static class ContractEndpoints
{
    public sealed record SafetyGateRequest(
        string ContractKey,
        string SheetTabName,
        IReadOnlyList<string> ObservedHeaders);

    public sealed record InventoryRequest(
        string WorkbookId,
        IReadOnlyList<WorkbookTabInventoryInput> Tabs);

    public sealed record QualityProfilerRequest(
        Guid? MigrationRunId,
        IReadOnlyList<QualityExceptionInput> Findings);

    public sealed record TriageExceptionRequest(
        QualityDisposition Disposition,
        string ResolutionNotes,
        long ExpectedRowVersion);

    public static RouteGroupBuilder MapMigrationContractEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/migration")
            .WithTags("Migration.ContractsAndQuality");

        group.MapGet("/contracts", async (
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new ListContractStatusesQuery(), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ListContractStatuses")
        .Produces<IReadOnlyList<ContractRegistryStatusDto>>(StatusCodes.Status200OK);

        group.MapPost("/contracts/safety-gate", async (
            [FromBody] SafetyGateRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new ExecuteContractSafetyGateCommand(
                    body.ContractKey,
                    body.SheetTabName,
                    body.ObservedHeaders,
                    idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ExecuteContractSafetyGate")
        .Produces<ContractSafetyGateResultDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPost("/contracts/inventory", async (
            [FromBody] InventoryRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new RunWorkbookInventoryCommand(
                    body.WorkbookId,
                    body.Tabs,
                    idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("RunWorkbookInventory")
        .Produces<WorkbookInventoryReportDto>(StatusCodes.Status200OK);

        group.MapGet("/quality-exceptions", async (
            Guid? runId,
            bool? blockingOnly,
            QualityDisposition? disposition,
            string? cursor,
            int? limit,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(
                new ListQualityExceptionsQuery(runId, blockingOnly, disposition, cursor, limit ?? 25), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ListQualityExceptions")
        .Produces<CursorPage<DataQualityExceptionDto>>(StatusCodes.Status200OK);

        group.MapPost("/quality-exceptions/profile", async (
            [FromBody] QualityProfilerRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new RunDataQualityProfilerCommand(
                    body.MigrationRunId,
                    body.Findings,
                    idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("RunDataQualityProfiler")
        .Produces<DataQualityProfileResultDto>(StatusCodes.Status200OK);

        group.MapPost("/quality-exceptions/{exceptionId:guid}/triage", async (
            Guid exceptionId,
            [FromBody] TriageExceptionRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new TriageQualityExceptionCommand(
                    exceptionId,
                    body.Disposition,
                    body.ResolutionNotes,
                    body.ExpectedRowVersion,
                    idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("TriageQualityException")
        .Produces<DataQualityExceptionDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status409Conflict);

        return group;
    }
}
