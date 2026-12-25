using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Billing.Payments.Commands.RecordPaymentTransaction;
using EduQuest.Application.Features.Billing.Payments.Commands.VoidPaymentTransaction;
using EduQuest.Application.Features.Billing.Payments.Queries.ListPaymentHistory;
using EduQuest.Domain.Billing.Payments;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Billing;

public static class PaymentEndpoints
{
    public sealed record RecordPaymentRequest(
        string? BusinessId,
        Guid SubscriptionId,
        decimal Amount,
        string CurrencyCode,
        DateOnly PeriodStartDate,
        DateOnly PeriodEndDate,
        DateOnly PaidOnDate,
        string PaymentMethod,
        string? ReferenceNumber);

    public sealed record VoidPaymentRequest(
        string VoidBusinessId,
        string AuditReason);

    public static RouteGroupBuilder MapPaymentEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/billing/payments")
            .WithTags("Billing.Payments");

        group.MapGet("/", async (
            Guid? subscriptionId,
            PaymentStatus? entryStatus,
            string? cursor,
            int? limit,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(
                new ListPaymentHistoryQuery(subscriptionId, entryStatus, cursor, limit ?? 25), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ListPaymentHistory")
        .Produces<CursorPage<PaymentLedgerItemDto>>(StatusCodes.Status200OK);

        group.MapPost("/", async (
            [FromBody] RecordPaymentRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new RecordPaymentTransactionCommand(
                    body.BusinessId,
                    body.SubscriptionId,
                    body.Amount,
                    body.CurrencyCode,
                    body.PeriodStartDate,
                    body.PeriodEndDate,
                    body.PaidOnDate,
                    body.PaymentMethod,
                    body.ReferenceNumber,
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(
                actorContext.CorrelationId,
                created => Results.Created($"/api/v1/billing/payments?subscriptionId={body.SubscriptionId}", created));
        })
        .WithName("RecordPaymentTransaction")
        .Produces<PaymentRecordedDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPost("/{paymentId:guid}/void", async (
            Guid paymentId,
            [FromBody] VoidPaymentRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new VoidPaymentTransactionCommand(
                    paymentId,
                    body.VoidBusinessId,
                    body.AuditReason,
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(
                actorContext.CorrelationId,
                created => Results.Created("/api/v1/billing/payments", created));
        })
        .WithName("VoidPaymentTransaction")
        .Produces<PaymentVoidedDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status409Conflict);

        return group;
    }
}
