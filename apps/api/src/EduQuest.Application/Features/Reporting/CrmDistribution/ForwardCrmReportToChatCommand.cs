using System.Text.Json;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Reporting.CrmDistribution;
using FluentValidation;

namespace EduQuest.Application.Features.Reporting.CrmDistribution;

public sealed record ForwardCrmReportToChatCommand(
    CrmReportKind ReportKind,
    string Title,
    string PurposeSummary,
    string PrimaryFileName,
    byte[] PrimaryFileBytes,
    string? ScheduleFileName,
    byte[]? ScheduleFileBytes,
    CrmDistributionFilterSnapshot Filter,
    IReadOnlyList<CrmBinaryExportFormat> Formats,
    CrmDeliveryVisibilityMode VisibilityMode,
    string? TargetSpaceName,
    IReadOnlyList<string> AuthorizedViewerEmails,
    bool SelfScopePerRecipientDm,
    string? CoverMessage,
    int RetentionDays,
    string IdempotencyKey,
    bool UseZohoBiginLive = false)
    : IControlledCommand<CrmReportDeliveryDto>
{
    public string CommandName => "Reporting.ForwardCrmReportToChat";
    public string? TargetEntityType => nameof(CrmReportDelivery);
    public string? TargetEntityId => "*";
}

public sealed class ForwardCrmReportToChatCommandValidator : AbstractValidator<ForwardCrmReportToChatCommand>
{
    public ForwardCrmReportToChatCommandValidator()
    {
        RuleFor(x => x.ReportKind).IsInEnum();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(220);
        RuleFor(x => x.PurposeSummary).MaximumLength(320);
        RuleFor(x => x.PrimaryFileName).NotEmpty().MaximumLength(260).When(x => !x.UseZohoBiginLive);
        RuleFor(x => x.PrimaryFileBytes)
            .NotNull()
            .Must(b => b.Length > 0 && b.Length <= 25 * 1024 * 1024)
            .When(x => !x.UseZohoBiginLive)
            .WithMessage("Uploaded CRM file must be non-empty and at most 25 MB.");
        RuleFor(x => x.Formats).NotEmpty().WithMessage("Select at least one output format (xlsx, csv, or pdf).");
        RuleFor(x => x.VisibilityMode).IsInEnum();
        RuleFor(x => x.TargetSpaceName)
            .NotEmpty()
            .When(x => x.VisibilityMode != CrmDeliveryVisibilityMode.DirectMessagePerAuthorizedEmail)
            .WithMessage("A target Google Chat Space is required for Space delivery modes.");
        RuleFor(x => x.AuthorizedViewerEmails)
            .NotEmpty()
            .When(x => x.VisibilityMode != CrmDeliveryVisibilityMode.DirectSpaceAttachmentWithMembershipAudit)
            .WithMessage("Specify at least one authorized viewer email address.");
        RuleFor(x => x.RetentionDays).InclusiveBetween(1, 90);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class ForwardCrmReportToChatCommandHandler(
    ICrmItineraryService itineraryService,
    ICrmActivityService activityService,
    ICrmDistributionRepository repository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<ForwardCrmReportToChatCommand, CrmReportDeliveryDto>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<Result<CrmReportDeliveryDto>> HandleAsync(
        ForwardCrmReportToChatCommand cmd,
        CancellationToken ct)
    {
        var user = await repository.ResolveCurrentUserAsync(actorContext.ActorId, actorContext.SessionId, ct);
        if (user is null)
            return Error.Unauthorized("CRM_ACTOR_UNRESOLVED", "Could not resolve the current authenticated user.");

        var utcNow = timeProvider.GetUtcNow();
        var formats = cmd.Formats.Distinct().ToArray();

        string windowLabel;
        string summaryJson;
        IReadOnlyList<string> includedNames;
        var generatedFiles = new List<(CrmBinaryExportFormat Format, ReportFileDto File)>();

        if (cmd.ReportKind == CrmReportKind.UpcomingItineraries)
        {
            var start = cmd.Filter.StartDate ?? DateOnly.FromDateTime(utcNow.UtcDateTime);
            var end = cmd.Filter.EndDate ?? start.AddDays(6);
            var input = new UpcomingItinerariesInput(
                cmd.PrimaryFileName, cmd.PrimaryFileBytes, start, end,
                cmd.Filter.ExcludedActors, cmd.Filter.IncludedActors, cmd.Filter.ActorPurposes,
                cmd.UseZohoBiginLive);
            var analysis = await itineraryService.AnalyzeAsync(input, ct);
            if (analysis.IsFailure) return analysis.Error;

            windowLabel = analysis.Value.WindowLabel;
            includedNames = analysis.Value.OwnerSections.Select(s => s.TaskOwner).ToArray();
            summaryJson = JsonSerializer.Serialize(analysis.Value, JsonOptions);

            foreach (var fmt in formats)
            {
                var exp = await itineraryService.ExportAsync(input, fmt, ct);
                if (exp.IsFailure) return exp.Error;
                generatedFiles.Add((fmt, exp.Value));
            }
        }
        else
        {
            var actStart = cmd.Filter.ActivityStart ?? DateOnly.FromDateTime(utcNow.UtcDateTime).AddDays(-6);
            var actDays = Math.Clamp(cmd.Filter.ActivityDays ?? 7, 1, 366);
            var planStart = cmd.Filter.PlanningStart ?? DateOnly.FromDateTime(utcNow.UtcDateTime).AddDays(1);
            var planEnd = cmd.Filter.PlanningEnd ?? planStart.AddDays(6);
            var input = new CrmActivityAnalysisInput(
                cmd.PrimaryFileName, cmd.PrimaryFileBytes, actStart, actDays, planStart, planEnd,
                cmd.Filter.LowThreshold, cmd.ScheduleFileName, cmd.ScheduleFileBytes,
                cmd.Filter.PlanCompleteConfirmed, cmd.Filter.ExcludedActors, null,
                cmd.Filter.IncludedActors, cmd.Filter.ActorPurposes, cmd.UseZohoBiginLive);
            var analysis = await activityService.AnalyzeAsync(input, ct);
            if (analysis.IsFailure) return analysis.Error;

            windowLabel = $"{analysis.Value.ActivityStart:dd MMM yyyy} - {analysis.Value.ActivityEnd:dd MMM yyyy}";
            includedNames = analysis.Value.Actors.Select(a => a.PersonName).ToArray();
            summaryJson = JsonSerializer.Serialize(analysis.Value, JsonOptions);

            foreach (var fmt in formats)
            {
                var exp = await activityService.ExportAsync(input, fmt, ct);
                if (exp.IsFailure) return exp.Error;
                generatedFiles.Add((fmt, exp.Value));
            }
        }

        var primary = generatedFiles[0].File;
        var additional = generatedFiles
            .Skip(1)
            .Select(g => new CrmStoredArtifactEntry(
                g.Format.ToString().ToLowerInvariant(),
                g.File.FileName,
                g.File.ContentType,
                Convert.ToBase64String(g.File.Content)))
            .ToArray();

        var businessId = await repository.NextDeliveryBusinessIdAsync(ct);
        var delivery = CrmReportDelivery.CreatePending(
            businessId: businessId,
            scheduleId: null,
            ownerApplicationUserId: user.Value.UserId,
            senderDisplayName: user.Value.DisplayName,
            senderEmail: user.Value.NormalizedEmail,
            reportKind: cmd.ReportKind,
            title: cmd.Title,
            purposeSummary: cmd.PurposeSummary,
            windowLabel: windowLabel,
            includedActorsJson: JsonSerializer.Serialize(includedNames, JsonOptions),
            visibilityMode: cmd.VisibilityMode,
            targetSpaceName: cmd.TargetSpaceName,
            coverMessage: cmd.CoverMessage,
            selfScopePerRecipientDm: cmd.SelfScopePerRecipientDm,
            reportSummaryJson: summaryJson,
            primaryFileName: primary.FileName,
            primaryContentType: primary.ContentType,
            primaryFileBytes: primary.Content,
            additionalArtifactsJson: additional.Length > 0 ? JsonSerializer.Serialize(additional, JsonOptions) : null,
            authorizedViewerEmails: cmd.AuthorizedViewerEmails,
            expiresAtUtc: utcNow.AddDays(Math.Clamp(cmd.RetentionDays, 1, 90)),
            utcNow: utcNow,
            enqueueOutboxDispatch: true);

        await repository.AddDeliveryAsync(delivery, ct);
        return CrmDistributionDtoMapper.ToDeliveryDto(delivery);
    }
}
