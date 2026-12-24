using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Core.Departments.Commands;
using EduQuest.Application.Features.Core.Departments.Queries;
using EduQuest.Domain.Core.Departments;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Core;

public static class DepartmentEndpoints
{
    public sealed record CreateDepartmentRequest(string? BusinessId, string Name, string? Description, Guid? ParentDepartmentId);
    public sealed record UpdateDepartmentRequest(string Name, string? Description, DepartmentStatus Status, Guid? ParentDepartmentId, long ExpectedRowVersion);
    public sealed record AssignHeadRequest(Guid HeadEmployeeId, long ExpectedRowVersion);

    public static RouteGroupBuilder MapDepartmentEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/core/departments")
            .WithTags("Core.Departments");

        group.MapGet("/", async (
            DepartmentStatus? status,
            string? search,
            string? cursor,
            int? limit,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(
                new ListDepartmentsQuery(status, search, cursor, limit ?? 25), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ListDepartments")
        .Produces<CursorPage<DepartmentDto>>(StatusCodes.Status200OK);

        group.MapGet("/{departmentId:guid}", async (
            Guid departmentId,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new GetDepartmentByIdQuery(departmentId), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("GetDepartmentById")
        .Produces<DepartmentDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (
            [FromBody] CreateDepartmentRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new CreateDepartmentCommand(
                    body.BusinessId,
                    body.Name,
                    body.Description,
                    body.ParentDepartmentId,
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(
                actorContext.CorrelationId,
                created => Results.Created($"/api/v1/core/departments/{created.Id}", created));
        })
        .WithName("CreateDepartment")
        .Produces<DepartmentCreatedDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{departmentId:guid}", async (
            Guid departmentId,
            [FromBody] UpdateDepartmentRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new UpdateDepartmentCommand(
                    departmentId,
                    body.Name,
                    body.Description,
                    body.Status,
                    body.ParentDepartmentId,
                    body.ExpectedRowVersion,
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("UpdateDepartment")
        .Produces<DepartmentUpdatedDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{departmentId:guid}/head", async (
            Guid departmentId,
            [FromBody] AssignHeadRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new AssignDepartmentHeadCommand(
                    departmentId,
                    body.HeadEmployeeId,
                    body.ExpectedRowVersion,
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("AssignDepartmentHead")
        .Produces<DepartmentHeadAssignedDto>(StatusCodes.Status200OK);

        group.MapDelete("/{departmentId:guid}/head", async (
            Guid departmentId,
            [FromQuery] long expectedRowVersion,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new ClearDepartmentHeadCommand(
                    departmentId,
                    expectedRowVersion,
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ClearDepartmentHead")
        .Produces<DepartmentHeadClearedDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

        return group;
    }
}
