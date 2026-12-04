using System.Text.Json;
using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Domain.Reporting.Events;
using Microsoft.Extensions.Logging;

namespace EduQuest.Infrastructure.Persistence.Outbox;

/// <summary>
/// Thirteenth cross-context outbox consumer executing Google Sheets summary exports
/// outside Stage 8 PostgreSQL UnitOfWork transaction locks.
/// </summary>
public sealed class ReportingExportRequestedOutboxHandler(
    IReportingSheetExporter exporter,
    ILogger<ReportingExportRequestedOutboxHandler> logger)
    : IOutboxEventHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public string EventTypeFullName => typeof(ReportingExportRequestedDomainEvent).FullName!;

    public async Task HandleAsync(string payloadJson, string correlationId, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<ReportingExportRequestedDomainEvent>(payloadJson, JsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize ReportingExportRequestedDomainEvent.");

        var result = await exporter.ExportSummaryAsync(
            evt.ReportKey,
            evt.TargetSpreadsheetId,
            dryRun: false,
            ct);

        logger.LogInformation(
            "Processed ReportingExportRequested outbox event {EventId} for report {ReportKey} (Rows={RowCount}, DryRun={IsDryRun}, CorrelationId={CorrelationId}).",
            evt.EventId,
            result.ReportKey,
            result.ExportedRowCount,
            result.IsDryRun,
            correlationId);
    }
}
