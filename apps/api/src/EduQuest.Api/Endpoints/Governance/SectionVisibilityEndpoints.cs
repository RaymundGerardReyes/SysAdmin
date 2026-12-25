using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Governance.SectionVisibility.Commands;
using EduQuest.Application.Features.Governance.SectionVisibility.Queries;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Governance;

public static class SectionVisibilityEndpoints
{
    public sealed record HideSectionsRequest(
        string DocumentKey,
        IReadOnlyList<HideSectionSelection> Selections,
        string AuditReason);

    public sealed record RestoreSectionRequest(
        string DocumentKey,
        string SectionPath,
        string AuditReason);

    public static RouteGroupBuilder MapSectionVisibilityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/governance/section-visibility")
            .WithTags("Governance.SectionVisibility");

        group.MapGet("/hidden", async (
            string? documentKey,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new ListHiddenSectionsQuery(documentKey), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ListHiddenSections")
        .Produces<IReadOnlyList<HiddenSectionDto>>(StatusCodes.Status200OK);

        group.MapPost("/hide", async (
            [FromBody] HideSectionsRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new HideHeadingSectionsCommand(
                    body.DocumentKey,
                    body.Selections,
                    body.AuditReason,
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("HideHeadingSections")
        .Produces<HideHeadingSectionsResultDto>(StatusCodes.Status200OK);

        group.MapPost("/restore", async (
            [FromBody] RestoreSectionRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new RestoreHeadingSectionCommand(
                    body.DocumentKey,
                    body.SectionPath,
                    body.AuditReason,
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("RestoreHeadingSection")
        .Produces<RestoreHeadingSectionResultDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        return group;
    }
}
