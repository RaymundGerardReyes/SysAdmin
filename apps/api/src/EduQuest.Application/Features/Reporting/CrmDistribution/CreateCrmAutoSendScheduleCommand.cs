using System.Text.Json;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Reporting.CrmDistribution;
using FluentValidation;

namespace EduQuest.Application.Features.Reporting.CrmDistribution;

public sealed record CreateCrmAutoSendScheduleCommand(
    string Title,
    string PurposeSummary,
    CrmReportKind ReportKind,
    CrmScheduleSourceKind SourceKind,
    string? StagedFileName,
    byte[]? StagedFileBytes,
    string? StagedScheduleFileName,
    byte[]? StagedScheduleFileBytes,
    string? GoogleSheetId,
    string? GoogleSheetTabName,
    CrmDistributionFilterSnapshot Filter,
    IReadOnlyList<CrmBinaryExportFormat> Formats,
    CrmDeliveryVisibilityMode VisibilityMode,
    string? TargetSpaceName,
    IReadOnlyList<string> AuthorizedViewerEmails,
    bool SelfScopePerRecipientDm,
    string? CoverMessageTemplate,
    CrmScheduleCadence Cadence,
    int DaysOfWeekMask,
    TimeOnly LocalSendTime,
    string IanaTimeZone,
    DateOnly EffectiveFromDate,
    DateOnly? EffectiveUntilDate,
    int RollingWindowDays,
    int RetentionDays,
    string IdempotencyKey)
    : IControlledCommand<CrmAutoSendScheduleDto>
{
    public string CommandName => "Reporting.ManageCrmAutoSendSchedules";
    public string? TargetEntityType => nameof(CrmAutoSendSchedule);
    public string? TargetEntityId => "*";
}

public sealed class CreateCrmAutoSendScheduleCommandValidator : AbstractValidator<CreateCrmAutoSendScheduleCommand>
{
    public CreateCrmAutoSendScheduleCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.PurposeSummary).MaximumLength(320);
        RuleFor(x => x.ReportKind).IsInEnum();
        RuleFor(x => x.SourceKind).IsInEnum();
        RuleFor(x => x.StagedFileBytes)
            .Must(b => b is { Length: > 0 and <= 25 * 1024 * 1024 })
            .When(x => x.SourceKind == CrmScheduleSourceKind.StagedFile)
            .WithMessage("Staged CRM source file (.csv or .xlsx) is required when SourceKind is StagedFile.");
        RuleFor(x => x.GoogleSheetId)
            .NotEmpty().MaximumLength(160)
            .When(x => x.SourceKind == CrmScheduleSourceKind.GoogleSheet)
            .WithMessage("Google Sheet ID is required when SourceKind is GoogleSheet.");
        RuleFor(x => x.Formats).NotEmpty();
        RuleFor(x => x.VisibilityMode).IsInEnum();
        RuleFor(x => x.TargetSpaceName)
            .NotEmpty()
            .When(x => x.VisibilityMode != CrmDeliveryVisibilityMode.DirectMessagePerAuthorizedEmail);
        RuleFor(x => x.AuthorizedViewerEmails)
            .NotEmpty()
            .When(x => x.VisibilityMode != CrmDeliveryVisibilityMode.DirectSpaceAttachmentWithMembershipAudit);
        RuleFor(x => x.Cadence).IsInEnum();
        RuleFor(x => x.DaysOfWeekMask)
            .GreaterThan(0)
            .When(x => x.Cadence == CrmScheduleCadence.Weekly)
            .WithMessage("Select at least one weekday for Weekly cadence.");
        RuleFor(x => x.IanaTimeZone).NotEmpty().MaximumLength(80);
        RuleFor(x => x.RollingWindowDays).InclusiveBetween(1, 366);
        RuleFor(x => x.RetentionDays).InclusiveBetween(1, 90);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class CreateCrmAutoSendScheduleCommandHandler(
    ICrmDistributionRepository repository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<CreateCrmAutoSendScheduleCommand, CrmAutoSendScheduleDto>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<Result<CrmAutoSendScheduleDto>> HandleAsync(
        CreateCrmAutoSendScheduleCommand cmd,
        CancellationToken ct)
    {
        var user = await repository.ResolveCurrentUserAsync(actorContext.ActorId, actorContext.SessionId, ct);
        if (user is null)
            return Error.Unauthorized("CRM_ACTOR_UNRESOLVED", "Could not resolve authenticated schedule owner.");

        var utcNow = timeProvider.GetUtcNow();
        DateTimeOffset? nextRun;
        try
        {
            nextRun = CrmScheduleTimeCalculator.ComputeNextRunUtc(
                cmd.Cadence, cmd.DaysOfWeekMask, cmd.LocalSendTime, cmd.IanaTimeZone,
                cmd.EffectiveFromDate, cmd.EffectiveUntilDate, utcNow);
        }
        catch (DomainException ex)
        {
            return Error.Validation(ex.Code, ex.Message);
        }

        var cleanedEmails = cmd.AuthorizedViewerEmails
            .Select(e => e.Trim().ToLowerInvariant())
            .Where(e => e.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var businessId = await repository.NextScheduleBusinessIdAsync(ct);
        var formatCsv = string.Join(',', cmd.Formats.Distinct().Select(f => f.ToString().ToLowerInvariant()));

        var schedule = CrmAutoSendSchedule.Create(
            businessId: businessId,
            ownerApplicationUserId: user.Value.UserId,
            title: cmd.Title,
            purposeSummary: cmd.PurposeSummary,
            reportKind: cmd.ReportKind,
            sourceKind: cmd.SourceKind,
            stagedFileName: cmd.StagedFileName,
            stagedFileBytes: cmd.StagedFileBytes,
            stagedScheduleFileName: cmd.StagedScheduleFileName,
            stagedScheduleFileBytes: cmd.StagedScheduleFileBytes,
            googleSheetId: cmd.GoogleSheetId,
            googleSheetTabName: cmd.GoogleSheetTabName,
            filterSnapshotJson: JsonSerializer.Serialize(cmd.Filter, JsonOptions),
            formatListCsv: formatCsv,
            visibilityMode: cmd.VisibilityMode,
            targetSpaceName: cmd.TargetSpaceName,
            authorizedViewerEmailsJson: JsonSerializer.Serialize(cleanedEmails, JsonOptions),
            selfScopePerRecipientDm: cmd.SelfScopePerRecipientDm,
            coverMessageTemplate: cmd.CoverMessageTemplate,
            cadence: cmd.Cadence,
            daysOfWeekMask: cmd.DaysOfWeekMask,
            localSendTime: cmd.LocalSendTime,
            ianaTimeZone: cmd.IanaTimeZone,
            effectiveFromDate: cmd.EffectiveFromDate,
            effectiveUntilDate: cmd.EffectiveUntilDate,
            rollingWindowDays: cmd.RollingWindowDays,
            retentionDays: cmd.RetentionDays,
            nextRunAtUtc: nextRun);

        await repository.AddScheduleAsync(schedule, ct);
        var chatMap = await repository.GetOwnerChatStatusesAsync([user.Value.UserId], ct);
        var (connected, chatStatus) = chatMap.GetValueOrDefault(user.Value.UserId, (false, "NotConnected"));
        return CrmDistributionDtoMapper.ToScheduleDto(schedule, utcNow, connected, chatStatus);
    }
}
