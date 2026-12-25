using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Reporting.Exports;
using EduQuest.Domain.Common;
using EduQuest.Infrastructure.Persistence.Context;
using EduQuest.Infrastructure.Persistence.Queries.Reporting;
using Npgsql;

namespace EduQuest.Infrastructure.Reporting;

public sealed class ReportExportService(
    NpgsqlDataSource dataSource,
    EduQuestDbContext dbContext,
    IEnumerable<IReportFormatRenderer> renderers,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IReportExportService
{
    private readonly UsersAccessReportBuilder _usersBuilder = new(dataSource);
    private readonly MonthlySystemPurchasesReportBuilder _purchasesBuilder = new(dataSource, dbContext);
    private readonly IReadOnlyDictionary<ReportExportFormat, IReportFormatRenderer> _renderers =
        renderers.ToDictionary(r => r.Format);

    public async Task<Result<ReportPreviewDto>> PreviewAsync(ReportExportRequest request, CancellationToken ct)
    {
        var docResult = await BuildDocumentAsync(request, ct);
        if (docResult.IsFailure) return docResult.Error;
        var doc = docResult.Value;
        return new ReportPreviewDto(
            doc.ReportKey, doc.Title, doc.Subtitle, doc.PeriodLabel,
            doc.PrimaryRowCount, doc.Sections.Count, doc.Kpis, doc.GeneratedAtUtc);
    }

    public async Task<Result<ReportFileDto>> GenerateAsync(
        ReportExportRequest request,
        ReportExportFormat format,
        CancellationToken ct)
    {
        if (!_renderers.TryGetValue(format, out var renderer))
            return Error.Validation("REPORT_FORMAT_UNSUPPORTED", $"Unsupported export format '{format}'.");

        var docResult = await BuildDocumentAsync(request, ct);
        if (docResult.IsFailure) return docResult.Error;

        var doc = docResult.Value;
        var bytes = renderer.Render(doc);
        var fileName = $"eduquest-{doc.ReportKey}-{doc.PeriodLabel}.{renderer.FileExtension}";
        return new ReportFileDto(fileName, renderer.ContentType, bytes, doc.PrimaryRowCount);
    }

    private async Task<Result<ReportDocument>> BuildDocumentAsync(ReportExportRequest request, CancellationToken ct)
    {
        var key = ReportCatalogKeys.Normalize(request.ReportKey);
        var utcNow = timeProvider.GetUtcNow();
        var actor = string.IsNullOrWhiteSpace(actorContext.ActorId) ? "system" : actorContext.ActorId;

        return key switch
        {
            ReportCatalogKeys.UsersAccessSummary => await _usersBuilder.BuildAsync(request, actor, utcNow, ct),
            ReportCatalogKeys.MonthlySystemPurchases => await _purchasesBuilder.BuildAsync(request, actor, utcNow, ct),
            _ => Error.Validation("REPORT_KEY_UNSUPPORTED", $"Unsupported report key '{request.ReportKey}'.")
        };
    }
}
