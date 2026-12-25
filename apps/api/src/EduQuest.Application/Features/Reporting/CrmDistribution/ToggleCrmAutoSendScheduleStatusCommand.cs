using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Domain.Common;
using EduQuest.Domain.Reporting.CrmDistribution;
using FluentValidation;

namespace EduQuest.Application.Features.Reporting.CrmDistribution;

public sealed record ToggleCrmAutoSendScheduleStatusCommand(
    Guid ScheduleId,
    bool Pause,
    string IdempotencyKey)
    : IControlledCommand<CrmAutoSendScheduleDto>
{
    public string CommandName => "Reporting.ManageCrmAutoSendSchedules";
    public string? TargetEntityType => nameof(CrmAutoSendSchedule);
    public string? TargetEntityId => ScheduleId.ToString();
}

public sealed class ToggleCrmAutoSendScheduleStatusValidator : AbstractValidator<ToggleCrmAutoSendScheduleStatusCommand>
{
    public ToggleCrmAutoSendScheduleStatusValidator()
    {
        RuleFor(x => x.ScheduleId).NotEmpty();
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class ToggleCrmAutoSendScheduleStatusHandler(
    ICrmDistributionRepository repository,
    TimeProvider timeProvider)
    : IControlledCommandHandler<ToggleCrmAutoSendScheduleStatusCommand, CrmAutoSendScheduleDto>
{
    public async Task<Result<CrmAutoSendScheduleDto>> HandleAsync(
        ToggleCrmAutoSendScheduleStatusCommand cmd,
        CancellationToken ct)
    {
        var schedule = await repository.GetScheduleByIdAsync(cmd.ScheduleId, ct);
        if (schedule is null)
            return Error.NotFound("CRM_SCHEDULE_NOT_FOUND", $"Schedule '{cmd.ScheduleId}' was not found.");

        var utcNow = timeProvider.GetUtcNow();
        if (cmd.Pause)
        {
            schedule.Pause();
        }
        else
        {
            var next = CrmScheduleTimeCalculator.ComputeNextRunUtc(
                schedule.Cadence, schedule.DaysOfWeekMask, schedule.LocalSendTime,
                schedule.IanaTimeZone, schedule.EffectiveFromDate, schedule.EffectiveUntilDate, utcNow);
            schedule.Resume(next);
        }

        var chatMap = await repository.GetOwnerChatStatusesAsync([schedule.OwnerApplicationUserId], ct);
        var (connected, chatStatus) = chatMap.GetValueOrDefault(schedule.OwnerApplicationUserId, (false, "NotConnected"));
        return CrmDistributionDtoMapper.ToScheduleDto(schedule, utcNow, connected, chatStatus);
    }
}
