using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Billing.PaymentsDue;
using EduQuest.Application.Features.Billing.PurchaseRequests;
using EduQuest.Application.Features.Billing.PurchaseRequests.Commands;
using EduQuest.Application.Features.Billing.PurchaseRequests.Queries;
using EduQuest.Domain.Billing.PurchaseRequests;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Billing;

public static class PurchaseRequestEndpoints
{
    public sealed record SavePurchaseRequestDetailsRequest(
        string? CategoryName,
        string? SupplierName,
        string? SupplierAddress,
        VatStatus VatStatus,
        long ExpectedRowVersion,
        int? ReminderDays = null,
        int? RequestDays = null,
        bool CreateAutomatically = false);

    public sealed record RetryPurchaseRequestRequest(long ExpectedRowVersion);

    public static RouteGroupBuilder MapPurchaseRequestEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/billing/subscriptions/{subscriptionId:guid}/purchase-request")
            .WithTags("Billing.PurchaseRequests");

        group.MapGet("/", async (
            Guid subscriptionId,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new GetPurchaseRequestDetailsQuery(subscriptionId), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("GetPurchaseRequestDetails")
        .Produces<PurchaseRequestDetailsDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/", async (
            Guid subscriptionId,
            [FromBody] SavePurchaseRequestDetailsRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new SavePurchaseRequestDetailsCommand(
                    subscriptionId,
                    body.CategoryName,
                    body.SupplierName,
                    body.SupplierAddress,
                    body.VatStatus,
                    body.ReminderDays,
                    body.RequestDays,
                    body.CreateAutomatically,
                    body.ExpectedRowVersion,
                    idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("SavePurchaseRequestDetails")
        .Produces<PurchaseRequestDetailsDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/renewal-summary", async (
            Guid subscriptionId,
            HttpContext httpContext,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new PreviewRenewalSummaryQuery(subscriptionId), ct);
            if (result.IsFailure)
                return result.Error.ToProblemResult(actorContext.CorrelationId);

            httpContext.Response.Headers.ContentDisposition = $"inline; filename=\"{result.Value.FileName}\"";
            return Results.File(result.Value.Content, "application/pdf");
        })
        .WithName("PreviewRenewalSummary")
        .Produces(StatusCodes.Status200OK, contentType: "application/pdf")
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        endpoints.MapGet("/api/v1/billing/subscriptions/{subscriptionId:guid}/purchase-requests", async (
            Guid subscriptionId,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new ListPurchaseRequestsQuery(subscriptionId), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithTags("Billing.PurchaseRequests")
        .WithName("ListPurchaseRequests")
        .Produces<IReadOnlyList<PurchaseRequestDto>>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound);

        endpoints.MapPost("/api/v1/billing/purchase-requests/{purchaseRequestId:guid}/retry", async (
            Guid purchaseRequestId,
            [FromBody] RetryPurchaseRequestRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new RetryPurchaseRequestCommand(purchaseRequestId, body.ExpectedRowVersion, idempotencyKey ?? string.Empty), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithTags("Billing.PurchaseRequests")
        .WithName("RetryPurchaseRequest")
        .Produces<PurchaseRequestRetriedDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        endpoints.MapGet("/api/v1/billing/payments-due", async (
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new ListPaymentsDueQuery(), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithTags("Billing.Payments")
        .WithName("ListPaymentsDue")
        .Produces<PaymentsDueDto>(StatusCodes.Status200OK);

        return group;
    }
}
