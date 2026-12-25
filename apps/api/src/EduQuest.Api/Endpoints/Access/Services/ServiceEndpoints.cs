using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Access;
using EduQuest.Application.Features.Access.Services.Commands.CreateService;
using EduQuest.Application.Features.Access.Services.Queries.ListServices;
using EduQuest.Domain.Access.Services;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Access;

public static class ServiceEndpoints
{
    public sealed record CreateServiceRequest(
        string? BusinessId,
        string Name,
        string Category,
        string? ProviderVendor,
        string? PortalUrl,
        string? Notes);

    public sealed record UpdateServiceRequest(
        string Name,
        string Category,
        string? ProviderVendor,
        string? PortalUrl,
        ServiceStatus Status,
        string? Notes,
        long ExpectedRowVersion);

    public static RouteGroupBuilder MapServiceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/access/services")
            .WithTags("Access.Services");

        group.MapGet("/", async (
            ServiceStatus? status,
            string? search,
            string? cursor,
            int? limit,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(
                new ListServicesQuery(status, search, cursor, limit ?? 25), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ListServices")
        .Produces<CursorPage<ServiceDto>>(StatusCodes.Status200OK);

        group.MapPost("/", async (
            [FromBody] CreateServiceRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new CreateServiceCommand(
                    body.BusinessId,
                    body.Name,
                    body.Category,
                    body.ProviderVendor,
                    body.PortalUrl,
                    body.Notes,
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(
                actorContext.CorrelationId,
                created => Results.Created($"/api/v1/access/services/{created.Id}", created));
        })
        .WithName("CreateService")
        .Produces<ServiceCreatedDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/{serviceId:guid}", async (
            Guid serviceId,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new GetServiceByIdQuery(serviceId), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("GetServiceById")
        .Produces<ServiceDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{serviceId:guid}", async (
            Guid serviceId,
            [FromBody] UpdateServiceRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new UpdateServiceCommand(
                    serviceId,
                    body.Name,
                    body.Category,
                    body.ProviderVendor,
                    body.PortalUrl,
                    body.Status,
                    body.Notes,
                    body.ExpectedRowVersion,
                    idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("UpdateService")
        .Produces<ServiceUpdatedDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status409Conflict);

        return group;
    }
}
