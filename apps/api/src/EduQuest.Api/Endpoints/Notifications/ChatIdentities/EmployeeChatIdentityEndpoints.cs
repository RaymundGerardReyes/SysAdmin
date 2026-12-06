using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Notifications.ChatIdentities;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Notifications;

public static class EmployeeChatIdentityEndpoints
{
    public sealed record UpsertEmployeeChatIdentityRequest(
        string GoogleChatUserResourceName,
        string? DirectMessageSpaceName,
        string ResolutionSource);

    public sealed record RecordGoogleChatOnboardingEventRequest(
        string EmployeeWorkEmail,
        string GoogleChatUserResourceName,
        string DirectMessageSpaceName);

    public static RouteGroupBuilder MapEmployeeChatIdentityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/notifications/chat-identities")
            .WithTags("Notifications.ChatIdentities");

        group.MapGet("/{employeeId:guid}", async (
            Guid employeeId,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new GetEmployeeChatIdentityQuery(employeeId), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("GetEmployeeChatIdentity")
        .Produces<EmployeeChatIdentityDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{employeeId:guid}", async (
            Guid employeeId,
            [FromBody] UpsertEmployeeChatIdentityRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new UpsertEmployeeChatIdentityCommand(
                    employeeId,
                    body.GoogleChatUserResourceName,
                    body.DirectMessageSpaceName,
                    body.ResolutionSource,
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("UpsertEmployeeChatIdentity")
        .Produces<EmployeeChatIdentityDto>(StatusCodes.Status200OK);

        group.MapPost("/onboard-event", async (
            [FromBody] RecordGoogleChatOnboardingEventRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new RecordGoogleChatOnboardingEventCommand(
                    body.EmployeeWorkEmail,
                    body.GoogleChatUserResourceName,
                    body.DirectMessageSpaceName,
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("RecordGoogleChatOnboardingEvent")
        .Produces<EmployeeChatIdentityDto>(StatusCodes.Status200OK);

        return group;
    }
}
