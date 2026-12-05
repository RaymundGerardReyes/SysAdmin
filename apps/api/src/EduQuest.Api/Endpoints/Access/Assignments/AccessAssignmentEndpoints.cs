using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Access.Assignments.Commands.GrantEmployeeAccess;
using EduQuest.Application.Features.Access.Assignments.Commands.RemoveEmployeeAccess;
using EduQuest.Application.Features.Access.Assignments.Queries.GetEmployeesByService;
using EduQuest.Application.Features.Access.Assignments.Queries.GetServicesByEmployee;
using EduQuest.Domain.Access.Assignments;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Access;

public static class AccessAssignmentEndpoints
{
    public sealed record GrantEmployeeAccessRequest(
        Guid ServiceAccountId,
        Guid EmployeeId,
        string AccessRole);

    public sealed record RemoveEmployeeAccessRequest(
        string AuditReason,
        long ExpectedRowVersion);

    public static RouteGroupBuilder MapAccessAssignmentEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/access/assignments")
            .WithTags("Access.Assignments");

        group.MapGet("/by-service/{serviceId:guid}", async (
            Guid serviceId,
            EmployeeAccessStatus? status,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new GetEmployeesByServiceQuery(serviceId, status), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("GetEmployeesByService")
        .Produces<IReadOnlyList<ServiceEmployeeAccessItemDto>>(StatusCodes.Status200OK);

        group.MapGet("/by-employee/{employeeId:guid}", async (
            Guid employeeId,
            EmployeeAccessStatus? status,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new GetServicesByEmployeeQuery(employeeId, status), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("GetServicesByEmployee")
        .Produces<IReadOnlyList<EmployeeServiceAccessItemDto>>(StatusCodes.Status200OK);

        group.MapPost("/grant", async (
            [FromBody] GrantEmployeeAccessRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new GrantEmployeeAccessCommand(
                    body.ServiceAccountId,
                    body.EmployeeId,
                    body.AccessRole,
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(
                actorContext.CorrelationId,
                created => Results.Created($"/api/v1/access/assignments/by-service/{created.ServiceId}", created));
        })
        .WithName("GrantEmployeeAccess")
        .Produces<EmployeeAccessGrantedDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{assignmentId:guid}/remove", async (
            Guid assignmentId,
            [FromBody] RemoveEmployeeAccessRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new RemoveEmployeeAccessCommand(
                    assignmentId,
                    body.AuditReason,
                    body.ExpectedRowVersion,
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("RemoveEmployeeAccess")
        .Produces<EmployeeAccessRemovedDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status409Conflict);

        return group;
    }
}
