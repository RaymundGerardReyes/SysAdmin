using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Reporting.CrmDistribution;

public sealed record ListCrmAutoSendSchedulesQuery(int Limit = 50)
    : IQuery<IReadOnlyList<CrmAutoSendScheduleDto>>
{
    public string QueryName => "Reporting.ManageCrmAutoSendSchedules";
    public string TargetEntityType => "CrmAutoSendSchedule";
    public string TargetEntityId => "*";
}

public sealed class ListCrmAutoSendSchedulesHandler(
    ICrmDistributionRepository repository,
    TimeProvider timeProvider)
    : IQueryHandler<ListCrmAutoSendSchedulesQuery, IReadOnlyList<CrmAutoSendScheduleDto>>
{
    public async Task<Result<IReadOnlyList<CrmAutoSendScheduleDto>>> HandleAsync(
        ListCrmAutoSendSchedulesQuery query,
        CancellationToken ct)
    {
        var items = await repository.ListSchedulesAsync(Math.Clamp(query.Limit, 1, 200), ct);
        var ownerIds = items.Select(s => s.OwnerApplicationUserId).Distinct().ToArray();
        var chatMap = await repository.GetOwnerChatStatusesAsync(ownerIds, ct);
        var utcNow = timeProvider.GetUtcNow();

        IReadOnlyList<CrmAutoSendScheduleDto> dtos = items
            .Select(s =>
            {
                var (connected, chatStatus) = chatMap.GetValueOrDefault(s.OwnerApplicationUserId, (false, "NotConnected"));
                return CrmDistributionDtoMapper.ToScheduleDto(s, utcNow, connected, chatStatus);
            })
            .ToArray();
        return Result<IReadOnlyList<CrmAutoSendScheduleDto>>.Success(dtos);
    }
}
