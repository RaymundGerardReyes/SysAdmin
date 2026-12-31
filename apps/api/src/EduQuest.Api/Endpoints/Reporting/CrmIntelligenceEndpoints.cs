using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Reporting.CrmIntelligence;
using EduQuest.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace EduQuest.Api.Endpoints.Reporting;

public static class CrmIntelligenceEndpoints
{
    public static RouteGroupBuilder MapCrmIntelligenceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/reporting/crm")
            .WithTags("Reporting.CrmIntelligence");

        group.MapPost("/upcoming-itineraries/analyze", async (
            [FromBody] AnalyzeUpcomingItinerariesRequest body,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            byte[] bytes = [];
            if (!body.UseZohoBiginLive && !TryDecodeBase64(body.FileBase64, out bytes))
                return InvalidBase64Result(actorContext.CorrelationId);

            var result = await queryDispatcher.QueryAsync(
                new AnalyzeUpcomingItinerariesQuery(
                    body.FileName ?? "zoho-bigin-live.csv", bytes, body.StartDate, body.EndDate,
                    body.ExcludedOwners, body.IncludedOwners, body.ActorPurposes, body.UseZohoBiginLive),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("AnalyzeUpcomingItineraries")
        .Produces<UpcomingItinerariesReportDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/upcoming-itineraries/export", async (
            [FromBody] ExportUpcomingItinerariesRequest body,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            if (!TryParseBinaryFormat(body.Format, out var format))
                return InvalidFormatResult(actorContext.CorrelationId);

            byte[] bytes = [];
            if (!body.UseZohoBiginLive && !TryDecodeBase64(body.FileBase64, out bytes))
                return InvalidBase64Result(actorContext.CorrelationId);

            var result = await queryDispatcher.QueryAsync(
                new ExportUpcomingItinerariesQuery(
                    body.FileName ?? "zoho-bigin-live.csv", bytes, body.StartDate, body.EndDate, format,
                    body.ExcludedOwners, body.IncludedOwners, body.ActorPurposes, body.UseZohoBiginLive),
                ct);

            return result.IsFailure
                ? result.Error.ToProblemResult(actorContext.CorrelationId)
                : Results.File(result.Value.Content, result.Value.ContentType, result.Value.FileName);
        })
        .WithName("ExportUpcomingItineraries")
        .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/activity-logs/analyze", async (
            [FromBody] AnalyzeCrmActivityLogsRequest body,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            byte[] auditBytes = [];
            if (!body.UseZohoBiginLive && !TryDecodeBase64(body.AuditFileBase64, out auditBytes))
                return InvalidBase64Result(actorContext.CorrelationId);

            if (!TryDecodeOptionalBase64(body.ScheduleFileBase64, out var scheduleBytes))
                return InvalidBase64Result(actorContext.CorrelationId);

            var result = await queryDispatcher.QueryAsync(
                new AnalyzeCrmActivityLogsQuery(
                    body.AuditFileName ?? "zoho-bigin-audit-live.csv", auditBytes, body.ActivityStart, body.ActivityDays,
                    body.PlanningStart, body.PlanningEnd, body.LowThreshold,
                    body.ScheduleFileName, scheduleBytes, body.PlanCompleteConfirmed,
                    body.ExcludedDoneBy, body.IncludedDoneBy, body.ActorPurposes, body.UseZohoBiginLive),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("AnalyzeCrmActivityLogs")
        .Produces<CrmActivityReportDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/activity-logs/export", async (
            [FromBody] ExportCrmActivityLogsRequest body,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            if (!TryParseBinaryFormat(body.Format, out var format))
                return InvalidFormatResult(actorContext.CorrelationId);

            byte[] auditBytes = [];
            if (!body.UseZohoBiginLive && !TryDecodeBase64(body.AuditFileBase64, out auditBytes))
                return InvalidBase64Result(actorContext.CorrelationId);

            if (!TryDecodeOptionalBase64(body.ScheduleFileBase64, out var scheduleBytes))
                return InvalidBase64Result(actorContext.CorrelationId);

            var result = await queryDispatcher.QueryAsync(
                new ExportCrmActivityLogsQuery(
                    body.AuditFileName ?? "zoho-bigin-audit-live.csv", auditBytes, body.ActivityStart, body.ActivityDays,
                    body.PlanningStart, body.PlanningEnd, format, body.LowThreshold,
                    body.ScheduleFileName, scheduleBytes, body.PlanCompleteConfirmed,
                    body.ExcludedDoneBy, body.SelectedPerson, body.IncludedDoneBy, body.ActorPurposes, body.UseZohoBiginLive),
                ct);

            return result.IsFailure
                ? result.Error.ToProblemResult(actorContext.CorrelationId)
                : Results.File(result.Value.Content, result.Value.ContentType, result.Value.FileName);
        })
        .WithName("ExportCrmActivityLogs")
        .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        return group;
    }

    internal static bool TryDecodeOptionalBase64(string? raw, out byte[]? bytes)
    {
        bytes = null;
        if (string.IsNullOrWhiteSpace(raw)) return true;
        if (!TryDecodeBase64(raw, out var decoded)) return false;
        bytes = decoded;
        return true;
    }

    internal static bool TryDecodeBase64(string? raw, out byte[] bytes)
    {
        bytes = [];
        if (string.IsNullOrWhiteSpace(raw)) return false;
        try
        {
            var payload = raw.Trim();
            var commaIdx = payload.IndexOf(',', StringComparison.Ordinal);
            if (commaIdx >= 0 && payload[..commaIdx].Contains("base64", StringComparison.OrdinalIgnoreCase))
            {
                payload = payload[(commaIdx + 1)..];
            }
            bytes = Convert.FromBase64String(payload);
            return bytes.Length > 0;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    internal static bool TryParseBinaryFormat(string? raw, out CrmBinaryExportFormat format)
    {
        switch ((raw ?? string.Empty).Trim().ToLowerInvariant())
        {
            case "xlsx":
                format = CrmBinaryExportFormat.Xlsx;
                return true;
            case "pdf":
                format = CrmBinaryExportFormat.Pdf;
                return true;
            case "csv":
                format = CrmBinaryExportFormat.Csv;
                return true;
            default:
                format = default;
                return false;
        }
    }

    internal static IResult InvalidBase64Result(string correlationId) =>
        Error.Validation("CRM_FILE_BASE64_INVALID", "Uploaded CRM file payload must be a valid non-empty Base64 string.")
            .ToProblemResult(correlationId);

    internal static IResult InvalidFormatResult(string correlationId) =>
        Error.Validation("CRM_EXPORT_FORMAT_INVALID", "Supported export formats are: xlsx, csv, pdf.")
            .ToProblemResult(correlationId);
}
