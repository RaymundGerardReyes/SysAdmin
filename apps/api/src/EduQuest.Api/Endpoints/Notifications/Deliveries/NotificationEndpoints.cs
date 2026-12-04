using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Notifications.Deliveries.Commands.DismissNotification;
using EduQuest.Application.Features.Notifications.Deliveries.Commands.DispatchEventNotification;
using EduQuest.Application.Features.Notifications.Deliveries.Commands.EvaluateFutureDueNotifications;
using EduQuest.Application.Features.Notifications.Deliveries.Commands.MarkAllNotificationsRead;
using EduQuest.Application.Features.Notifications.Deliveries.Commands.MarkNotificationRead;
using EduQuest.Application.Features.Notifications.Deliveries.Queries.ListUserNotifications;
using EduQuest.Application.Features.Notifications.Rules.Commands;
using EduQuest.Domain.Notifications.Deliveries;
using EduQuest.Domain.Notifications.Rules;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Notifications;

public static class NotificationEndpoints
{
    public sealed record MarkReadRequest(bool Dismiss, long ExpectedRowVersion);

    public sealed record DismissNotificationRequest(long ExpectedRowVersion);

    public sealed record UpsertRuleRequest(
        string Code,
        string Name,
        NotificationTriggerType TriggerType,
        int? LeadDays,
        NotificationSeverity Severity,
        string TargetRoleOrScope,
        bool IsEnabled,
        string? Description,
        long? ExpectedRowVersion);

    public sealed record DispatchNotificationRequest(
        string DeduplicationKey,
        string? RuleCode,
        NotificationTriggerType TriggerType,
        NotificationSeverity Severity,
        string RecipientScope,
        string Title,
        string Message,
        string SubjectEntityType,
        string SubjectEntityId,
        string ActionRoute);

    public static RouteGroupBuilder MapNotificationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/notifications")
            .WithTags("Notifications");

        group.MapGet("/", async (
            bool? unreadOnly,
            string? cursor,
            int? limit,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(
                new ListUserNotificationsQuery(unreadOnly ?? false, cursor, limit ?? 25), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ListUserNotifications")
        .Produces<NotificationInboxPageDto>(StatusCodes.Status200OK);

        group.MapPost("/{notificationId:guid}/read", async (
            Guid notificationId,
            [FromBody] MarkReadRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new MarkNotificationReadCommand(
                    notificationId,
                    body.Dismiss,
                    body.ExpectedRowVersion,
                    idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("MarkNotificationRead")
        .Produces<NotificationReadDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{notificationId:guid}/dismiss", async (
            Guid notificationId,
            [FromBody] DismissNotificationRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new DismissNotificationCommand(
                    notificationId,
                    body.ExpectedRowVersion,
                    idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("DismissNotification")
        .Produces<NotificationDismissedDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/read-all", async (
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new MarkAllNotificationsReadCommand(idempotencyKey ?? string.Empty), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("MarkAllNotificationsRead")
        .Produces<MarkAllNotificationsReadDto>(StatusCodes.Status200OK);

        group.MapGet("/rules", async (
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(new ListNotificationRulesQuery(), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ListNotificationRules")
        .Produces<IReadOnlyList<NotificationRuleDto>>(StatusCodes.Status200OK);

        group.MapPut("/rules", async (
            [FromBody] UpsertRuleRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new UpsertNotificationRuleCommand(
                    body.Code,
                    body.Name,
                    body.TriggerType,
                    body.LeadDays,
                    body.Severity,
                    body.TargetRoleOrScope,
                    body.IsEnabled,
                    body.Description,
                    body.ExpectedRowVersion,
                    idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("UpsertNotificationRule")
        .Produces<NotificationRuleDto>(StatusCodes.Status200OK);

        group.MapPost("/dispatch", async (
            [FromBody] DispatchNotificationRequest body,
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new DispatchEventNotificationCommand(
                    body.DeduplicationKey,
                    body.RuleCode,
                    body.TriggerType,
                    body.Severity,
                    body.RecipientScope,
                    body.Title,
                    body.Message,
                    body.SubjectEntityType,
                    body.SubjectEntityId,
                    body.ActionRoute,
                    idempotencyKey ?? string.Empty),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("DispatchEventNotification")
        .Produces<NotificationDispatchedDto>(StatusCodes.Status200OK);

        group.MapPost("/evaluate-due", async (
            [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await dispatcher.SendAsync(
                new EvaluateFutureDueNotificationsCommand(idempotencyKey ?? string.Empty), ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("EvaluateFutureDueNotifications")
        .Produces<FutureDueSweepResultDto>(StatusCodes.Status200OK);

        return group;
    }
}
