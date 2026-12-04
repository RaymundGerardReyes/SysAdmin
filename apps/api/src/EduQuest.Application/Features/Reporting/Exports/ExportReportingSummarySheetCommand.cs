using System.Text.RegularExpressions;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Common;
using EduQuest.Domain.Reporting.Events;
using FluentValidation;

namespace EduQuest.Application.Features.Reporting.Exports;

public sealed record ReportingExportDispatchDto(
    string ReportKey,
    bool IsDryRun,
    Guid? QueuedOutboxEventId,
    int EstimatedRowCount,
    DateTimeOffset DispatchedAtUtc);

public sealed record ExportReportingSummarySheetCommand(
    string ReportKey,
    string? TargetSpreadsheetId,
    bool DryRun,
    string IdempotencyKey)
    : IControlledCommand<ReportingExportDispatchDto>
{
    public string CommandName => "Reporting.ExportSummarySheet";
    public string? TargetEntityType => "ReportingExport";
    public string? TargetEntityId => ReportKey;
}

public sealed partial class ExportReportingSummarySheetValidator
    : AbstractValidator<ExportReportingSummarySheetCommand>
{
    private static readonly HashSet<string> AllowedReportKeys =
        new(StringComparer.OrdinalIgnoreCase) { "SubscriptionDueSummary" };

    [GeneratedRegex("^[A-Za-z0-9_-]{10,128}$", RegexOptions.Compiled)]
    private static partial Regex SpreadsheetIdRegex();

    public ExportReportingSummarySheetValidator()
    {
        RuleFor(x => x.ReportKey)
            .NotEmpty()
            .Must(key => AllowedReportKeys.Contains(key.Trim()))
            .WithMessage("Unsupported reportKey. Allowed values: SubscriptionDueSummary.");

        RuleFor(x => x.TargetSpreadsheetId)
            .Must(id => string.IsNullOrWhiteSpace(id) || SpreadsheetIdRegex().IsMatch(id.Trim()))
            .WithMessage("TargetSpreadsheetId must be 10–128 alphanumeric, underscore, or hyphen characters.");

        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class ExportReportingSummarySheetHandler(
    ISubscriptionRepository subscriptionRepository,
    IUnitOfWork unitOfWork,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<ExportReportingSummarySheetCommand, ReportingExportDispatchDto>
{
    public async Task<Result<ReportingExportDispatchDto>> HandleAsync(
        ExportReportingSummarySheetCommand command,
        CancellationToken ct)
    {
        var utcNow = timeProvider.GetUtcNow();
        var today = DateOnly.FromDateTime(utcNow.UtcDateTime);
        var summaries = await subscriptionRepository.ListDueSummariesAsync(
            serviceId: null,
            status: SubscriptionStatus.Active,
            today: today,
            ct: ct);

        const string canonicalKey = "SubscriptionDueSummary";
        var cleanSheetId = string.IsNullOrWhiteSpace(command.TargetSpreadsheetId)
            ? null
            : command.TargetSpreadsheetId.Trim();

        if (command.DryRun)
        {
            return new ReportingExportDispatchDto(
                ReportKey: canonicalKey,
                IsDryRun: true,
                QueuedOutboxEventId: null,
                EstimatedRowCount: summaries.Count,
                DispatchedAtUtc: utcNow);
        }

        // Stage inside Stage 8 DB transaction (zero external HTTP I/O inside UnitOfWork locks)
        var eventId = Guid.CreateVersion7();
        unitOfWork.StageDomainEvent(new ReportingExportRequestedDomainEvent(
            EventId: eventId,
            ReportKey: canonicalKey,
            TargetSpreadsheetId: cleanSheetId,
            RequestedByActorId: actorContext.ActorId,
            OccurredAtUtc: utcNow));

        return new ReportingExportDispatchDto(
            ReportKey: canonicalKey,
            IsDryRun: false,
            QueuedOutboxEventId: eventId,
            EstimatedRowCount: summaries.Count,
            DispatchedAtUtc: utcNow);
    }
}
