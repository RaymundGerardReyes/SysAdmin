using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Identity.Users.Commands;
using EduQuest.Application.Features.Identity.Users.Queries;
using EduQuest.Domain.Identity.Users;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Identity;

public static partial class UserAndAccessControlEndpoints
{
    public sealed record CreateUserRequest(
        string? BusinessId,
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

    public sealed record SuspendUserRequest(long ExpectedRowVersion, string AuditReason);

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

        group.MapPost("/users/{userId:guid}/suspend", async (
            Guid userId,
            [FromBody] SuspendUserRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new SuspendApplicationUserCommand(
                    userId,
                    body.ExpectedRowVersion,
                    body.AuditReason,
                    idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("SuspendApplicationUser")
        .Produces<ApplicationUserSuspendedDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status412PreconditionFailed);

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

        MapRoleEndpoints(group);
        MapResourcePolicyEndpoints(group);

        return group;
    }
}
