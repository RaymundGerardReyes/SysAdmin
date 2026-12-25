using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Governance.SafeRestore.Commands;
using EduQuest.Application.Features.Governance.SafeRestore.Queries;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Governance;

public static class SafeRestoreEndpoints
{
    public sealed record SafeRestoreRequest(
        Guid TargetVersionId,
        long ExpectedLiveRowVersion,
        IReadOnlyCollection<string> FieldMask,
        string AuditReason,
        string? ExpectedLiveSnapshotJson = null);

    public static RouteGroupBuilder MapSafeRestoreEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/governance/safe-restore")
            .WithTags("Governance.SafeRestore");

        group.MapGet("/versions", async (
            string entityType,
            string entityId,
            int? limit,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(
                new ListRecordVersionsQuery(entityType, entityId, limit ?? 25),
                ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ListRecordVersions")
        .Produces<IReadOnlyList<RecordVersionSummaryDto>>(StatusCodes.Status200OK);

        group.MapGet("/versions/{versionId:guid}/diff", async (
            Guid versionId,
            [FromQuery] string[]? fields,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(
                new CompareRecordVersionDiffQuery(versionId, fields),
                ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("CompareRecordVersionDiff")
        .Produces<RecordVersionDiffDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/restore", async (
            [FromBody] SafeRestoreRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new SafeRestoreRecordFieldsCommand(
                    TargetVersionId: body.TargetVersionId,
                    ExpectedLiveRowVersion: body.ExpectedLiveRowVersion,
                    FieldMask: body.FieldMask,
                    AuditReason: body.AuditReason,
                    IdempotencyKey: idempotencyKey ?? string.Empty,
                    ExpectedLiveSnapshotJson: body.ExpectedLiveSnapshotJson),
                ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("SafeRestoreRecordFields")
        .Produces<SafeRestoreResultDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        return group;
    }
}
