using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Domain.Common;
using EduQuest.Domain.Reporting.CrmDistribution;
using FluentValidation;

namespace EduQuest.Application.Features.Reporting.CrmDistribution;

public sealed record TriggerCrmAutoSendScheduleNowCommand(
    Guid ScheduleId,
    string IdempotencyKey)
    : IControlledCommand<CrmAutoSendScheduleDto>
{
    public string CommandName => "Reporting.ManageCrmAutoSendSchedules";
    public string? TargetEntityType => nameof(CrmAutoSendSchedule);
    public string? TargetEntityId => ScheduleId.ToString();
}

public sealed class TriggerCrmAutoSendScheduleNowValidator : AbstractValidator<TriggerCrmAutoSendScheduleNowCommand>
{
    public TriggerCrmAutoSendScheduleNowValidator()
    {
        RuleFor(x => x.ScheduleId).NotEmpty();
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class TriggerCrmAutoSendScheduleNowHandler(
    ICrmDistributionRepository repository,
    TimeProvider timeProvider)
    : IControlledCommandHandler<TriggerCrmAutoSendScheduleNowCommand, CrmAutoSendScheduleDto>
{
    public async Task<Result<CrmAutoSendScheduleDto>> HandleAsync(
        TriggerCrmAutoSendScheduleNowCommand cmd,
        CancellationToken ct)
    {
        var schedule = await repository.GetScheduleByIdAsync(cmd.ScheduleId, ct);
        if (schedule is null)
            return Error.NotFound("CRM_SCHEDULE_NOT_FOUND", $"Schedule '{cmd.ScheduleId}' was not found.");

        var utcNow = timeProvider.GetUtcNow();
        schedule.TriggerManualRun(utcNow);

        var chatMap = await repository.GetOwnerChatStatusesAsync([schedule.OwnerApplicationUserId], ct);
        var (connected, chatStatus) = chatMap.GetValueOrDefault(schedule.OwnerApplicationUserId, (false, "NotConnected"));
        return CrmDistributionDtoMapper.ToScheduleDto(schedule, utcNow, connected, chatStatus);
    }
}
