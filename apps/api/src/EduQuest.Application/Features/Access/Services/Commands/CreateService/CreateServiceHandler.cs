using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Access.Services;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Access.Services.Commands.CreateService;

public sealed class CreateServiceHandler(IServiceRepository serviceRepository)
    : IControlledCommandHandler<CreateServiceCommand, ServiceCreatedDto>
{
    public async Task<Result<ServiceCreatedDto>> HandleAsync(CreateServiceCommand command, CancellationToken ct)
    {
        var businessId = ServiceBusinessId.Create(command.BusinessId);
        if (await serviceRepository.ExistsByBusinessIdAsync(businessId, ct))
        {
            return Error.Conflict("SERVICE_BUSINESS_ID_EXISTS", $"Service '{businessId.Value}' already exists.");
        }

        var service = Service.Create(
            businessId,
            command.Name,
            command.Category,
            command.ProviderVendor,
            command.PortalUrl,
            command.Notes);

        await serviceRepository.AddAsync(service, ct);
        return new ServiceCreatedDto(
            service.Id,
            service.BusinessId.Value,
            service.Name,
            service.Status.ToString(),
            service.RowVersion);
    }
}
