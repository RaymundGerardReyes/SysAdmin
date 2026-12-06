using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Access.Services;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Access;

public sealed record GetServiceByIdQuery(Guid ServiceId) : IQuery<ServiceDto>
{
    public string QueryName => "Access.GetServiceById";
    public string? TargetEntityType => nameof(Service);
    public string? TargetEntityId => ServiceId.ToString();
}

public sealed class GetServiceByIdValidator : AbstractValidator<GetServiceByIdQuery>
{
    public GetServiceByIdValidator()
    {
        RuleFor(x => x.ServiceId).NotEmpty();
    }
}

public sealed class GetServiceByIdHandler(IServiceRepository serviceRepository)
    : IQueryHandler<GetServiceByIdQuery, ServiceDto>
{
    public async Task<Result<ServiceDto>> HandleAsync(GetServiceByIdQuery query, CancellationToken ct)
    {
        var dto = await serviceRepository.GetDtoByIdAsync(query.ServiceId, ct);
        return dto is not null
            ? dto
            : Error.NotFound("SERVICE_NOT_FOUND", "Service was not found.");
    }
}
