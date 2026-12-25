using EduQuest.Domain.Common;

namespace EduQuest.Application.Abstractions.Reporting;

public enum ReportExportFormat
{
    Xlsx = 1,
    Csv = 2,
    Pdf = 3,
    Docx = 4
}

public enum ReportColumnKind
{
    Text = 0,
    Integer = 1,
    Decimal = 2,
    Date = 3,
    DateTimeUtc = 4
}

public sealed record ReportKpiItem(
    string Label,
    string Value,
    string? Detail = null);

public sealed record ReportColumnDefinition(
    string Header,
    ReportColumnKind Kind = ReportColumnKind.Text);

public sealed record ReportTableSection(
    string SheetName,
    string Title,
    IReadOnlyList<ReportColumnDefinition> Columns,
    IReadOnlyList<IReadOnlyList<object?>> Rows);

public sealed record ReportDocument(
    string ReportKey,
    string Title,
    string Subtitle,
    string PeriodLabel,
    string GeneratedByActorId,
    DateTimeOffset GeneratedAtUtc,
    IReadOnlyList<ReportKpiItem> Kpis,
    IReadOnlyList<ReportTableSection> Sections,
    int PrimaryRowCount);

public sealed record ReportExportRequest(
    string ReportKey,
    int? Year = null,
    int? Month = null,
    bool IncludeInactive = false,
    bool IncludeVoided = false);

public sealed record ReportPreviewDto(
    string ReportKey,
    string Title,
    string Subtitle,
    string PeriodLabel,
    int PrimaryRowCount,
    int SectionCount,
    IReadOnlyList<ReportKpiItem> Kpis,
    DateTimeOffset GeneratedAtUtc);

public sealed record ReportFileDto(
    string FileName,
    string ContentType,
    byte[] Content,
    int PrimaryRowCount);

public interface IReportFormatRenderer
{
    ReportExportFormat Format { get; }
    string FileExtension { get; }
    string ContentType { get; }
    byte[] Render(ReportDocument document);
}

public interface IReportExportService
{
    Task<Result<ReportPreviewDto>> PreviewAsync(ReportExportRequest request, CancellationToken ct);
    Task<Result<ReportFileDto>> GenerateAsync(ReportExportRequest request, ReportExportFormat format, CancellationToken ct);
}
