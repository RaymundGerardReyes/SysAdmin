using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Application.Features.Migration.Sync.Commands.SyncLoginRegistrySheet;
using EduQuest.Application.Features.Migration.Sync.Queries.GetLoginRegistrySyncHealth;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Migration;

public static class LoginRegistrySyncEndpoints
{
    public sealed record TriggerSyncRequest(
        string Mode,
        string? SpreadsheetId,
        IReadOnlyList<LoginRegistrySheetEntry>? InlineEntries);

    public static RouteGroupBuilder MapLoginRegistrySyncEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/migration/login-registry-sync")
            .WithTags("Migration.LoginRegistrySync");

        group.MapGet("/health", async (
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new GetLoginRegistrySyncHealthQuery(), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("GetLoginRegistrySyncHealth")
        .Produces<LoginRegistrySyncHealthDto>(StatusCodes.Status200OK);

        group.MapPost("/run", async (
            [FromBody] TriggerSyncRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new SyncLoginRegistrySheetCommand(
                    body.Mode,
                    body.SpreadsheetId,
                    body.InlineEntries,
                    idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("SyncLoginRegistrySheet")
        .Produces<LoginRegistrySyncResultDto>(StatusCodes.Status200OK);

        return group;
    }
}
