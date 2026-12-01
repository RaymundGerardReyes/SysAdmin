using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Identity.AccessControl.Commands;
using EduQuest.Application.Features.Identity.AccessControl.Queries;
using EduQuest.Application.Features.Identity.Users.Commands;
using EduQuest.Application.Features.Identity.Users.Queries;
using EduQuest.Domain.Identity.AccessControl;
using EduQuest.Domain.Identity.Users;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Identity;

public static class UserAndAccessControlEndpoints
{
    public sealed record CreateUserRequest(
        string BusinessId,
        string Email,
        string DisplayName,
        Guid? LinkedEmployeeId,
        string? CredentialVaultUri);

    public sealed record UpdateUserRequest(
        string DisplayName,
        Guid? LinkedEmployeeId,
        string? CredentialVaultUri,
        long ExpectedRowVersion);

    public sealed record ReactivateUserRequest(long ExpectedRowVersion, string AuditReason);

    public sealed record CreateRoleRequest(string Code, string Name, string Description);

    public sealed record SetRolePermissionsRequest(
        IReadOnlyCollection<Guid> PermissionIds,
        long ExpectedRowVersion,
        string AuditReason);

    public sealed record CreateResourcePolicyRequest(
        Guid ApplicationUserId,
        string OperationCode,
        string ResourceType,
        string ResourceIdPattern,
        PolicyEffect Effect,
        string AuditReason);

    public static RouteGroupBuilder MapUserAndAccessControlEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/identity")
            .WithTags("Identity.AccessControl");

        group.MapGet("/users", async (
            [FromQuery] ApplicationUserStatus? status,
            [FromQuery] string? search,
            [FromQuery] string? cursor,
            [FromQuery] int? pageSize,
            IQueryDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(
                new ListApplicationUsersQuery(status, search, cursor, pageSize ?? 25),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ListApplicationUsers")
        .Produces<CursorPage<ApplicationUserSummaryDto>>(StatusCodes.Status200OK);

        group.MapGet("/users/{userId:guid}", async (
            Guid userId,
            IQueryDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(new GetApplicationUserByIdQuery(userId), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("GetApplicationUserById")
        .Produces<ApplicationUserDetailDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/users", async (
            [FromBody] CreateUserRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new CreateApplicationUserCommand(
                    body.BusinessId,
                    body.Email,
                    body.DisplayName,
                    body.LinkedEmployeeId,
                    body.CredentialVaultUri,
                    idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(
                actorContext.CorrelationId,
                dto => Results.Created($"/api/v1/identity/users/{dto.Id}", dto));
        })
        .WithName("CreateApplicationUser")
        .Produces<ApplicationUserCreatedDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/users/{userId:guid}", async (
            Guid userId,
            [FromBody] UpdateUserRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new UpdateApplicationUserCommand(
                    userId,
                    body.DisplayName,
                    body.LinkedEmployeeId,
                    body.CredentialVaultUri,
                    body.ExpectedRowVersion,
                    idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("UpdateApplicationUser")
        .Produces<ApplicationUserUpdatedDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/users/{userId:guid}/reactivate", async (
            Guid userId,
            [FromBody] ReactivateUserRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new ReactivateApplicationUserCommand(
                    userId,
                    body.ExpectedRowVersion,
                    body.AuditReason,
                    idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ReactivateApplicationUser")
        .Produces<ApplicationUserReactivatedDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/users/{userId:guid}/sessions", async (
            Guid userId,
            [FromQuery] bool? activeOnly,
            IQueryDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(
                new ListUserSessionsQuery(userId, activeOnly ?? true),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ListUserSessions")
        .Produces<IReadOnlyList<UserSessionSummaryDto>>(StatusCodes.Status200OK);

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

        group.MapGet("/resource-policies", async (
            [FromQuery] Guid? userId,
            [FromQuery] string? resourceType,
            [FromQuery] string? cursor,
            [FromQuery] int? pageSize,
            IQueryDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.QueryAsync(
                new ListResourcePoliciesQuery(userId, resourceType, cursor, pageSize ?? 25),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ListResourcePolicies")
        .Produces<CursorPage<ResourcePolicyDto>>(StatusCodes.Status200OK);

        group.MapPost("/resource-policies", async (
            [FromBody] CreateResourcePolicyRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new CreateResourcePolicyCommand(
                    body.ApplicationUserId,
                    body.OperationCode,
                    body.ResourceType,
                    body.ResourceIdPattern,
                    body.Effect,
                    body.AuditReason,
                    idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(
                actorContext.CorrelationId,
                dto => Results.Created($"/api/v1/identity/resource-policies/{dto.Id}", dto));
        })
        .WithName("CreateResourcePolicy")
        .Produces<ResourcePolicyDto>(StatusCodes.Status201Created);

        group.MapDelete("/resource-policies/{policyId:guid}", async (
            Guid policyId,
            [FromQuery] string auditReason,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new DeleteResourcePolicyCommand(policyId, auditReason, idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId, _ => Results.NoContent());
        })
        .WithName("DeleteResourcePolicy")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status404NotFound);

        return group;
    }
}
