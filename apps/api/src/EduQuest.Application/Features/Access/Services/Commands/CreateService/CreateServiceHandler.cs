using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Access.Services;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Access.Services.Commands.CreateService;

public sealed class CreateServiceHandler(
    IServiceRepository serviceRepository,
    IApplicationUserRepository userRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<CreateServiceCommand, ServiceCreatedDto>
{
    public async Task<Result<ServiceCreatedDto>> HandleAsync(CreateServiceCommand command, CancellationToken ct)
    {
        var businessId = string.IsNullOrWhiteSpace(command.BusinessId)
            ? await serviceRepository.NextBusinessIdAsync(ct)
            : ServiceBusinessId.Create(command.BusinessId);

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

        var createdByActorId = string.IsNullOrWhiteSpace(actorContext.ActorId) ? "system" : actorContext.ActorId;
        var createdByDisplayName = createdByActorId;
        var actorUserId = await userRepository.ResolveActorUserIdAsync(actorContext.ActorId, actorContext.SessionId, ct);
        if (actorUserId.HasValue)
        {
            var actorUser = await userRepository.GetByIdAsync(actorUserId.Value, ct);
            if (actorUser is not null && !string.IsNullOrWhiteSpace(actorUser.DisplayName))
            {
                createdByDisplayName = actorUser.DisplayName;
            }
        }

        return new ServiceCreatedDto(
            service.Id,
            service.BusinessId.Value,
            service.Name,
            service.Status.ToString(),
            service.RowVersion,
            createdByActorId,
            createdByDisplayName,
            timeProvider.GetUtcNow());
    }
}
