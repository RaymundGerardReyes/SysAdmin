using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Reporting.CrmDistribution;
using EduQuest.Domain.Common;
using EduQuest.Domain.Reporting.CrmDistribution;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Reporting;

public static class CrmDistributionEndpoints
{
    public static RouteGroupBuilder MapCrmDistributionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/reporting/crm")
            .WithTags("Reporting.CrmDistribution");

        group.MapPost("/forward", async (
            [FromBody] ForwardCrmReportToChatRequest body,
            HttpContext http,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            if (!Enum.TryParse<CrmReportKind>(body.ReportKind, true, out var kind) ||
                !Enum.TryParse<CrmDeliveryVisibilityMode>(body.VisibilityMode, true, out var mode))
            {
                return Error.Validation("CRM_FORWARD_INVALID_ENUM", "Invalid reportKind or visibilityMode.")
                    .ToProblemResult(actorContext.CorrelationId);
            }

            byte[] primaryBytes = [];
            if ((!body.UseZohoBiginLive && !CrmIntelligenceEndpoints.TryDecodeBase64(body.PrimaryFileBase64, out primaryBytes)) ||
                !CrmIntelligenceEndpoints.TryDecodeOptionalBase64(body.ScheduleFileBase64, out var scheduleBytes))
            {
                return CrmIntelligenceEndpoints.InvalidBase64Result(actorContext.CorrelationId);
            }

            var formats = ParseFormats(body.Formats);
            if (formats.Count == 0) return CrmIntelligenceEndpoints.InvalidFormatResult(actorContext.CorrelationId);

            var res = await dispatcher.SendAsync(new ForwardCrmReportToChatCommand(
                kind, body.Title, body.PurposeSummary, body.PrimaryFileName ?? "zoho-bigin-live.csv", primaryBytes,
                body.ScheduleFileName, scheduleBytes, body.Filter, formats, mode,
                body.TargetSpaceName, body.AuthorizedViewerEmails ?? [], body.SelfScopePerRecipientDm,
                body.CoverMessage, body.RetentionDays, ResolveIdempotencyKey(http), body.UseZohoBiginLive), ct);

            return res.ToHttpResult(actorContext.CorrelationId, v => Results.Created($"/api/v1/reporting/crm/shared/{v.Id}", v));
        })
        .WithName("ForwardCrmReportToChat")
        .Produces<CrmReportDeliveryDto>(StatusCodes.Status201Created)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/spaces/{spaceId}/viewer-alignment", async (
            string spaceId,
            [FromBody] InspectSpaceViewerAlignmentRequest body,
            IQueryDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var res = await dispatcher.QueryAsync(
                new InspectChatSpaceViewerAlignmentQuery(spaceId, body.AllowlistedEmails ?? []), ct);
            return res.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("InspectChatSpaceViewerAlignment")
        .Produces<CrmSpaceViewerAlignmentDto>(StatusCodes.Status200OK);

        group.MapGet("/schedules", async (
            IQueryDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var res = await dispatcher.QueryAsync(new ListCrmAutoSendSchedulesQuery(), ct);
            return res.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ListCrmAutoSendSchedules")
        .Produces<IReadOnlyList<CrmAutoSendScheduleDto>>(StatusCodes.Status200OK);

        group.MapPost("/schedules", async (
            [FromBody] CreateCrmAutoSendScheduleRequest body,
            HttpContext http,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            if (!Enum.TryParse<CrmReportKind>(body.ReportKind, true, out var kind) ||
                !Enum.TryParse<CrmScheduleSourceKind>(body.SourceKind, true, out var sourceKind) ||
                !Enum.TryParse<CrmDeliveryVisibilityMode>(body.VisibilityMode, true, out var mode) ||
                !Enum.TryParse<CrmScheduleCadence>(body.Cadence, true, out var cadence) ||
                !TimeOnly.TryParse(body.LocalSendTime, out var localTime))
            {
                return Error.Validation("CRM_SCHEDULE_INVALID_INPUT", "Invalid schedule enum or HH:mm localSendTime.")
                    .ToProblemResult(actorContext.CorrelationId);
            }

            if (!CrmIntelligenceEndpoints.TryDecodeOptionalBase64(body.StagedFileBase64, out var stagedBytes) ||
                !CrmIntelligenceEndpoints.TryDecodeOptionalBase64(body.StagedScheduleFileBase64, out var stagedSchedBytes))
            {
                return CrmIntelligenceEndpoints.InvalidBase64Result(actorContext.CorrelationId);
            }

            var formats = ParseFormats(body.Formats);
            if (formats.Count == 0) return CrmIntelligenceEndpoints.InvalidFormatResult(actorContext.CorrelationId);

            var res = await dispatcher.SendAsync(new CreateCrmAutoSendScheduleCommand(
                body.Title, body.PurposeSummary, kind, sourceKind, body.StagedFileName, stagedBytes,
                body.StagedScheduleFileName, stagedSchedBytes, body.GoogleSheetId, body.GoogleSheetTabName,
                body.Filter, formats, mode, body.TargetSpaceName, body.AuthorizedViewerEmails ?? [],
                body.SelfScopePerRecipientDm, body.CoverMessageTemplate, cadence, body.DaysOfWeekMask,
                localTime, body.IanaTimeZone, body.EffectiveFromDate, body.EffectiveUntilDate,
                body.RollingWindowDays, body.RetentionDays, ResolveIdempotencyKey(http)), ct);

            return res.ToHttpResult(actorContext.CorrelationId, v => Results.Created($"/api/v1/reporting/crm/schedules/{v.Id}", v));
        })
        .WithName("CreateCrmAutoSendSchedule")
        .Produces<CrmAutoSendScheduleDto>(StatusCodes.Status201Created);

        group.MapPost("/schedules/{scheduleId:guid}/status", async (
            Guid scheduleId,
            [FromBody] ToggleScheduleStatusRequest body,
            HttpContext http,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var res = await dispatcher.SendAsync(
                new ToggleCrmAutoSendScheduleStatusCommand(scheduleId, body.Pause, ResolveIdempotencyKey(http)), ct);
            return res.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ToggleCrmAutoSendScheduleStatus")
        .Produces<CrmAutoSendScheduleDto>(StatusCodes.Status200OK);

        group.MapPost("/schedules/{scheduleId:guid}/run-now", async (
            Guid scheduleId,
            HttpContext http,
            ICommandDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var res = await dispatcher.SendAsync(
                new TriggerCrmAutoSendScheduleNowCommand(scheduleId, ResolveIdempotencyKey(http)), ct);
            return res.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("TriggerCrmAutoSendScheduleNow")
        .Produces<CrmAutoSendScheduleDto>(StatusCodes.Status200OK);

        group.MapGet("/deliveries", async (
            IQueryDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var res = await dispatcher.QueryAsync(new ListCrmReportDeliveriesQuery(), ct);
            return res.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("ListCrmReportDeliveries")
        .Produces<IReadOnlyList<CrmReportDeliveryDto>>(StatusCodes.Status200OK);

        group.MapGet("/shared/{deliveryId:guid}", async (
            Guid deliveryId,
            IQueryDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var res = await dispatcher.QueryAsync(new GetSharedCrmReportByIdQuery(deliveryId), ct);
            return res.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("GetSharedCrmReportById")
        .Produces<CrmSharedReportDetailDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/shared/{deliveryId:guid}/download", async (
            Guid deliveryId,
            string? format,
            IQueryDispatcher dispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var res = await dispatcher.QueryAsync(new DownloadSharedCrmReportFileQuery(deliveryId, format), ct);
            return res.IsFailure
                ? res.Error.ToProblemResult(actorContext.CorrelationId)
                : Results.File(res.Value.Content, res.Value.ContentType, res.Value.FileName);
        })
        .WithName("DownloadSharedCrmReportFile")
        .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
        .ProducesProblem(StatusCodes.Status403Forbidden);

        return group;
    }

    private static IReadOnlyList<CrmBinaryExportFormat> ParseFormats(IReadOnlyList<string>? raw)
    {
        var list = new List<CrmBinaryExportFormat>();
        foreach (var item in raw ?? [])
        {
            if (CrmIntelligenceEndpoints.TryParseBinaryFormat(item, out var fmt) && !list.Contains(fmt))
                list.Add(fmt);
        }
        return list;
    }

    private static string ResolveIdempotencyKey(HttpContext http) =>
        http.Request.Headers.TryGetValue("Idempotency-Key", out var val) && !string.IsNullOrWhiteSpace(val)
            ? val.ToString().Trim()
            : $"crm-{Guid.NewGuid():N}";
}
