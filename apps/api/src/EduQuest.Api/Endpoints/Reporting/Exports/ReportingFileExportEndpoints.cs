using EduQuest.Api.Extensions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Reporting.Exports;
using EduQuest.Domain.Common;

namespace EduQuest.Api.Endpoints.Reporting.Exports;

public static class ReportingFileExportEndpoints
{
    public static RouteGroupBuilder MapReportingFileExportEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/reporting/exports/files")
            .WithTags("Reporting.Exports");

        group.MapGet("/{reportKey}/preview", async (
            string reportKey,
            int? year,
            int? month,
            bool? includeInactive,
            bool? includeVoided,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            var result = await queryDispatcher.QueryAsync(
                new PreviewReportExportQuery(
                    reportKey,
                    year,
                    month,
                    includeInactive ?? false,
                    includeVoided ?? false),
                ct);
            return result.ToHttpResult(actorContext.CorrelationId);
        })
        .WithName("PreviewReportExport")
        .Produces<ReportPreviewDto>(StatusCodes.Status200OK)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/{reportKey}", async (
            string reportKey,
            string format,
            int? year,
            int? month,
            bool? includeInactive,
            bool? includeVoided,
            IQueryDispatcher queryDispatcher,
            ICurrentActorContext actorContext,
            CancellationToken ct) =>
        {
            if (!TryParseFormat(format, out var parsedFormat))
            {
                return Error.Validation(
                    "REPORT_FORMAT_INVALID",
                    "Supported export formats are: xlsx, csv, pdf, docx.")
                    .ToProblemResult(actorContext.CorrelationId);
            }

            var result = await queryDispatcher.QueryAsync(
                new GenerateReportFileQuery(
                    reportKey,
                    parsedFormat,
                    year,
                    month,
                    includeInactive ?? false,
                    includeVoided ?? false),
                ct);

            if (result.IsFailure)
                return result.Error.ToProblemResult(actorContext.CorrelationId);

            return Results.File(
                result.Value.Content,
                contentType: result.Value.ContentType,
                fileDownloadName: result.Value.FileName);
        })
        .WithName("DownloadReportFile")
        .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status403Forbidden);

        return group;
    }

    private static bool TryParseFormat(string? raw, out ReportExportFormat format)
    {
        switch ((raw ?? string.Empty).Trim().ToLowerInvariant())
        {
            case "xlsx":
                format = ReportExportFormat.Xlsx;
                return true;
            case "csv":
                format = ReportExportFormat.Csv;
                return true;
            case "pdf":
                format = ReportExportFormat.Pdf;
                return true;
            case "docx":
            case "word":
                format = ReportExportFormat.Docx;
                return true;
            default:
                format = default;
                return false;
        }
    }
}
