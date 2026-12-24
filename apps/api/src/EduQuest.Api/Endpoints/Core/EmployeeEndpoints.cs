using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Core.Employees.Commands;
using EduQuest.Application.Features.Core.Employees.Queries;
using EduQuest.Domain.Core.Employees;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Core;

public static class EmployeeEndpoints
{
    public sealed record CreateEmployeeRequest(
        string? BusinessId,
        string FirstName,
        string? MiddleName,
        string LastName,
        string? Suffix,
        string WorkEmail,
        Guid DepartmentId,
        string JobTitle,
        DateOnly StartDate,
        DateOnly? EndDate = null,
        EmploymentStatus InitialStatus = EmploymentStatus.Active);

    public sealed record UpdateEmployeeDepartmentRequest(Guid NewDepartmentId, long ExpectedRowVersion);

    public sealed record UpdateEmployeeStatusRequest(
        EmploymentStatus NewStatus,
        DateOnly? EndDate,
        string AuditReason,
        long ExpectedRowVersion);

    public sealed record ResolveDuplicatePersonRequest(
        bool MergeIntoPrimary,
        Guid? PrimaryEmployeeId,
        string AuditReason,
        long ExpectedRowVersion);

    public static RouteGroupBuilder MapEmployeeEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/core/employees")
            .WithTags("Core.Employees");

        group.MapGet("/", async (
            Guid? departmentId,
            EmploymentStatus? status,
            DuplicateReviewStatus? duplicateStatus,
            string? search,
            string? cursor,
            int? limit,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(
                new ListEmployeesQuery(departmentId, status, duplicateStatus, search, cursor, limit ?? 25), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ListEmployees")
        .Produces<CursorPage<EmployeeListItemDto>>(StatusCodes.Status200OK);

        group.MapGet("/{employeeId:guid}/360", async (
            Guid employeeId,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new GetEmployee360ProfileQuery(employeeId), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("GetEmployee360Profile")
        .Produces<Employee360ProfileDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (
            [FromBody] CreateEmployeeRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new CreateEmployeeCommand(
                    body.BusinessId,
                    body.FirstName,
                    body.MiddleName,
                    body.LastName,
                    body.Suffix,
                    body.WorkEmail,
                    body.DepartmentId,
                    body.JobTitle,
                    body.StartDate,
                    body.EndDate,
                    body.InitialStatus,
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(
                actorContext.CorrelationId,
                created => Results.Created($"/api/v1/core/employees/{created.Id}/360", created));
        })
        .WithName("CreateEmployee")
        .Produces<EmployeeCreatedDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{employeeId:guid}/department", async (
            Guid employeeId,
            [FromBody] UpdateEmployeeDepartmentRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new UpdateEmployeeDepartmentCommand(
                    employeeId,
                    body.NewDepartmentId,
                    body.ExpectedRowVersion,
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("UpdateEmployeeDepartment")
        .Produces<EmployeeDepartmentUpdatedDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{employeeId:guid}/status", async (
            Guid employeeId,
            [FromBody] UpdateEmployeeStatusRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new UpdateEmployeeStatusCommand(
                    employeeId,
                    body.NewStatus,
                    body.EndDate,
                    body.AuditReason,
                    body.ExpectedRowVersion,
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("UpdateEmployeeStatus")
        .Produces<EmployeeStatusUpdatedDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{employeeId:guid}/resolve-duplicate", async (
            Guid employeeId,
            [FromBody] ResolveDuplicatePersonRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new ResolveDuplicatePersonCommand(
                    employeeId,
                    body.MergeIntoPrimary,
                    body.PrimaryEmployeeId,
                    body.AuditReason,
                    body.ExpectedRowVersion,
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ResolveDuplicatePerson")
        .Produces<DuplicatePersonResolvedDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{employeeId:guid}", async (
            Guid employeeId,
            [FromBody] UpdateEmployeeProfileRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new UpdateEmployeeProfileCommand(
                    employeeId,
                    body.FirstName,
                    body.MiddleName,
                    body.LastName,
                    body.Suffix,
                    body.WorkEmail,
                    body.JobTitle,
                    body.ExpectedRowVersion,
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("UpdateEmployeeProfile")
        .Produces<EmployeeProfileUpdatedDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status409Conflict);

        return group;
    }

    public sealed record UpdateEmployeeProfileRequest(
        string FirstName,
        string? MiddleName,
        string LastName,
        string? Suffix,
        string WorkEmail,
        string JobTitle,
        long ExpectedRowVersion);
}
