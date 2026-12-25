using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Reporting.Exports;

public static class ReportCatalogKeys
{
    public const string UsersAccessSummary = "users-access-summary";
    public const string MonthlySystemPurchases = "monthly-system-purchases";

    public static bool IsSupported(string? key) =>
        string.Equals(key?.Trim(), UsersAccessSummary, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(key?.Trim(), MonthlySystemPurchases, StringComparison.OrdinalIgnoreCase);

    public static string Normalize(string key) => key.Trim().ToLowerInvariant();
}

public sealed record PreviewReportExportQuery(
    string ReportKey,
    int? Year = null,
    int? Month = null,
    bool IncludeInactive = false,
    bool IncludeVoided = false)
    : IQuery<ReportPreviewDto>
{
    public string QueryName => "Reporting.ExportReportFiles";
    public string? TargetEntityType => "ReportingExport";
    public string? TargetEntityId => ReportKey;
}

public sealed class PreviewReportExportValidator : AbstractValidator<PreviewReportExportQuery>
{
    public PreviewReportExportValidator()
    {
        RuleFor(x => x.ReportKey)
            .NotEmpty()
            .Must(ReportCatalogKeys.IsSupported)
            .WithMessage("Unsupported reportKey. Allowed: users-access-summary, monthly-system-purchases.");
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100).When(x => x.Year.HasValue);
        RuleFor(x => x.Month).InclusiveBetween(1, 12).When(x => x.Month.HasValue);
    }
}

public sealed class PreviewReportExportHandler(IReportExportService exportService)
    : IQueryHandler<PreviewReportExportQuery, ReportPreviewDto>
{
    public Task<Result<ReportPreviewDto>> HandleAsync(PreviewReportExportQuery query, CancellationToken ct) =>
        exportService.PreviewAsync(
            new ReportExportRequest(
                ReportCatalogKeys.Normalize(query.ReportKey),
                query.Year,
                query.Month,
                query.IncludeInactive,
                query.IncludeVoided),
            ct);
}

public sealed record GenerateReportFileQuery(
    string ReportKey,
    ReportExportFormat Format,
    int? Year = null,
    int? Month = null,
    bool IncludeInactive = false,
    bool IncludeVoided = false)
    : IQuery<ReportFileDto>
{
    public string QueryName => "Reporting.ExportReportFiles";
    public string? TargetEntityType => "ReportingExport";
    public string? TargetEntityId => ReportKey;
}

public sealed class GenerateReportFileValidator : AbstractValidator<GenerateReportFileQuery>
{
    public GenerateReportFileValidator()
    {
        RuleFor(x => x.ReportKey)
            .NotEmpty()
            .Must(ReportCatalogKeys.IsSupported)
            .WithMessage("Unsupported reportKey. Allowed: users-access-summary, monthly-system-purchases.");
        RuleFor(x => x.Format).IsInEnum();
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100).When(x => x.Year.HasValue);
        RuleFor(x => x.Month).InclusiveBetween(1, 12).When(x => x.Month.HasValue);
    }
}

public sealed class GenerateReportFileHandler(IReportExportService exportService)
    : IQueryHandler<GenerateReportFileQuery, ReportFileDto>
{
    public Task<Result<ReportFileDto>> HandleAsync(GenerateReportFileQuery query, CancellationToken ct) =>
        exportService.GenerateAsync(
            new ReportExportRequest(
                ReportCatalogKeys.Normalize(query.ReportKey),
                query.Year,
                query.Month,
                query.IncludeInactive,
                query.IncludeVoided),
            query.Format,
            ct);
}
