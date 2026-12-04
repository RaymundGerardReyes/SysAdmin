using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Identity.AccessControl.Commands;
using EduQuest.Application.Features.Identity.AccessControl.Queries;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Identity;

public static partial class UserAndAccessControlEndpoints
{
    public sealed record CreateRoleRequest(string Code, string Name, string Description);

    public sealed record SetRolePermissionsRequest(
        IReadOnlyCollection<Guid> PermissionIds,
        long ExpectedRowVersion,
        string AuditReason);

    private static void MapRoleEndpoints(RouteGroupBuilder group)
    {
        group.MapGet("/roles", async (
            IQueryDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new ListRolesQuery(), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ListRoles")
        .Produces<IReadOnlyList<RoleSummaryDto>>(StatusCodes.Status200OK);

        group.MapPost("/roles", async (
            [FromBody] CreateRoleRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new CreateRoleCommand(
                    body.Code,
                    body.Name,
                    body.Description,
                    idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(
                actorContext.CorrelationId,
                dto => Results.Created($"/api/v1/identity/roles/{dto.Id}", dto));
        })
        .WithName("CreateRole")
        .Produces<RoleCreatedDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/roles/{roleId:guid}/permissions", async (
            Guid roleId,
            [FromBody] SetRolePermissionsRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new SetRolePermissionsCommand(
                    roleId,
                    body.PermissionIds,
                    body.ExpectedRowVersion,
                    body.AuditReason,
                    idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("SetRolePermissions")
        .Produces<RolePermissionsUpdatedDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status412PreconditionFailed);

        group.MapGet("/permissions", async (
            [FromQuery] string? module,
            IQueryDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new ListPermissionsQuery(module), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ListPermissions")
        .Produces<IReadOnlyList<PermissionSummaryDto>>(StatusCodes.Status200OK);

        group.MapPost("/users/{userId:guid}/roles/{roleId:guid}", async (
            Guid userId,
            Guid roleId,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new AssignUserRoleCommand(userId, roleId, idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("AssignUserRole")
        .Produces<UserRoleChangedDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapDelete("/users/{userId:guid}/roles/{roleId:guid}", async (
            Guid userId,
            Guid roleId,
            [FromQuery] string auditReason,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new RevokeUserRoleCommand(userId, roleId, auditReason, idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("RevokeUserRole")
        .Produces<UserRoleChangedDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status412PreconditionFailed);
    }
}
