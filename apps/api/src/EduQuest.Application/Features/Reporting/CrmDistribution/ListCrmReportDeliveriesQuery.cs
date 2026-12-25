using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Reporting.CrmDistribution;

public sealed record ListCrmReportDeliveriesQuery(int Limit = 50)
    : IQuery<IReadOnlyList<CrmReportDeliveryDto>>
{
    public string QueryName => "Reporting.ForwardCrmReportToChat";
    public string TargetEntityType => "CrmReportDelivery";
    public string TargetEntityId => "*";
}

public sealed class ListCrmReportDeliveriesHandler(ICrmDistributionRepository repository)
    : IQueryHandler<ListCrmReportDeliveriesQuery, IReadOnlyList<CrmReportDeliveryDto>>
{
    public async Task<Result<IReadOnlyList<CrmReportDeliveryDto>>> HandleAsync(
        ListCrmReportDeliveriesQuery query,
        CancellationToken ct)
    {
        var items = await repository.ListDeliveriesAsync(Math.Clamp(query.Limit, 1, 200), ct);
        IReadOnlyList<CrmReportDeliveryDto> dtos = items.Select(CrmDistributionDtoMapper.ToDeliveryDto).ToArray();
        return Result<IReadOnlyList<CrmReportDeliveryDto>>.Success(dtos);
    }
}
