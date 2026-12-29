using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Access;
using EduQuest.Application.Features.Access.Accounts.Commands.CreateServiceAccount;
using EduQuest.Application.Features.Access.Accounts.Commands.RecordProviderVerification;
using EduQuest.Application.Features.Access.Accounts.Commands.UpdateExternalAccountStatus;
using EduQuest.Application.Features.Access.Accounts.Queries.ListServiceAccounts;
using EduQuest.Domain.Access.Accounts;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Access;

public static class ServiceAccountEndpoints
{
    public sealed record CreateServiceAccountRequest(
        Guid ServiceId,
        string AccountIdentifier,
        string DisplayLabel,
        bool IsSharedAccount,
        string? Password = null);

    public sealed record RecordProviderVerificationRequest(
        ProviderVerificationStatus VerificationStatus,
        string? VerificationNotes,
        long ExpectedRowVersion);

    public sealed record UpdateExternalAccountStatusRequest(
        ExternalAccountStatus NewStatus,
        string? AuditReason,
        long ExpectedRowVersion);

    public static RouteGroupBuilder MapServiceAccountEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/access/service-accounts")
            .WithTags("Access.ServiceAccounts");

        group.MapGet("/", async (
            Guid? serviceId,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new ListServiceAccountsQuery(serviceId), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ListServiceAccounts")
        .Produces<IReadOnlyList<ServiceAccountDto>>(StatusCodes.Status200OK);

        group.MapPost("/", async (
            [FromBody] CreateServiceAccountRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new CreateServiceAccountCommand(
                    body.ServiceId,
                    body.AccountIdentifier,
                    body.DisplayLabel,
                    body.IsSharedAccount,
                    AccountPasswordInput.FromRequest(body.Password),
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(
                actorContext.CorrelationId,
                created => Results.Created($"/api/v1/access/service-accounts/{created.Id}", created));
        })
        .WithName("CreateServiceAccount")
        .Produces<ServiceAccountCreatedDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{serviceAccountId:guid}/verify", async (
            Guid serviceAccountId,
            [FromBody] RecordProviderVerificationRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new RecordProviderVerificationCommand(
                    serviceAccountId,
                    body.VerificationStatus,
                    body.VerificationNotes,
                    body.ExpectedRowVersion,
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("RecordProviderVerification")
        .Produces<ProviderVerificationRecordedDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{serviceAccountId:guid}/status", async (
            Guid serviceAccountId,
            [FromBody] UpdateExternalAccountStatusRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new UpdateExternalAccountStatusCommand(
                    serviceAccountId,
                    body.NewStatus,
                    body.AuditReason,
                    body.ExpectedRowVersion,
                    idempotencyKey ?? string.Empty),
                ct);

            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("UpdateExternalAccountStatus")
        .Produces<ExternalAccountStatusUpdatedDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapGet("/{serviceAccountId:guid}", async (
            Guid serviceAccountId,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new GetServiceAccountByIdQuery(serviceAccountId), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("GetServiceAccountById")
        .Produces<ServiceAccountDetailDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{serviceAccountId:guid}", async (
            Guid serviceAccountId,
            [FromBody] UpdateServiceAccountRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new UpdateServiceAccountCommand(
                    serviceAccountId,
                    body.DisplayLabel,
                    AccountPasswordInput.FromRequest(body.NewPassword),
                    body.RemovePassword,
                    body.ExpectedRowVersion,
                    idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("UpdateServiceAccount")
        .Produces<ServiceAccountUpdatedDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status409Conflict);

        return group;
    }

    public sealed record UpdateServiceAccountRequest(
        string DisplayLabel,
        long ExpectedRowVersion,
        string? NewPassword = null,
        bool RemovePassword = false);
}
