using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Billing.Subscriptions;
using EduQuest.Application.Features.Billing.Subscriptions.Commands.CreateSubscription;
using EduQuest.Application.Features.Billing.Subscriptions.Commands.UpdateVerifiedNextDue;
using EduQuest.Application.Features.Billing.Subscriptions.Queries.GetSubscriptionDueSummary;
using EduQuest.Domain.Billing.Subscriptions;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Billing;

public static class SubscriptionEndpoints
{
    public sealed record CreateSubscriptionRequest(
        string? BusinessId,
        Guid ServiceId,
        string PlanName,
        BillingCycle Cycle,
        decimal ExpectedAmount,
        string CurrencyCode);

    public sealed record UpdateVerifiedNextDueRequest(
        DateOnly VerifiedNextDueDate,
        BillingVerificationStatus VerificationStatus,
        string? VerificationNotes,
        long ExpectedRowVersion);

    public sealed record UpdateSubscriptionRequest(
        string PlanName,
        BillingCycle Cycle,
        decimal ExpectedAmount,
        string CurrencyCode,
        long ExpectedRowVersion);

    public sealed record ChangeSubscriptionStatusRequest(
        SubscriptionStatus NewStatus,
        long ExpectedRowVersion,
        string AuditReason);

    public static RouteGroupBuilder MapSubscriptionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/billing/subscriptions")
            .WithTags("Billing.Subscriptions");

        group.MapGet("/due-summary", async (
            Guid? subscriptionId,
            Guid? serviceId,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(
                new GetSubscriptionDueSummaryQuery(subscriptionId, serviceId), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("GetSubscriptionDueSummary")
        .Produces<IReadOnlyList<SubscriptionDueSummaryDto>>(StatusCodes.Status200OK);

        group.MapPost("/", async (
            [FromBody] CreateSubscriptionRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new CreateSubscriptionCommand(
                    body.BusinessId,
                    body.ServiceId,
                    body.PlanName,
                    body.Cycle,
                    body.ExpectedAmount,
                    body.CurrencyCode,
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(
                actorContext.CorrelationId,
                created => Results.Created($"/api/v1/billing/subscriptions/{created.Id}", created));
        })
        .WithName("CreateSubscription")
        .Produces<SubscriptionCreatedDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{subscriptionId:guid}/verify-due", async (
            Guid subscriptionId,
            [FromBody] UpdateVerifiedNextDueRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new UpdateVerifiedNextDueCommand(
                    subscriptionId,
                    body.VerifiedNextDueDate,
                    body.VerificationStatus,
                    body.VerificationNotes,
                    body.ExpectedRowVersion,
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("UpdateVerifiedNextDue")
        .Produces<SubscriptionDueVerifiedDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/{subscriptionId:guid}", async (
            Guid subscriptionId,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new GetSubscriptionByIdQuery(subscriptionId), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("GetSubscriptionById")
        .Produces<SubscriptionDueSummaryDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{subscriptionId:guid}", async (
            Guid subscriptionId,
            [FromBody] UpdateSubscriptionRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new UpdateSubscriptionCommand(
                    subscriptionId,
                    body.PlanName,
                    body.Cycle,
                    body.ExpectedAmount,
                    body.CurrencyCode,
                    body.ExpectedRowVersion,
                    idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("UpdateSubscription")
        .Produces<SubscriptionUpdatedDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{subscriptionId:guid}/status", async (
            Guid subscriptionId,
            [FromBody] ChangeSubscriptionStatusRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new ChangeSubscriptionStatusCommand(
                    subscriptionId,
                    body.NewStatus,
                    body.ExpectedRowVersion,
                    body.AuditReason,
                    idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ChangeSubscriptionStatus")
        .Produces<SubscriptionStatusChangedDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        return group;
    }
}
