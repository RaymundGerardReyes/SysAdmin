using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Billing.Subscriptions.Commands.CreateSubscription;

public sealed class CreateSubscriptionHandler(
    ISubscriptionRepository subscriptionRepository,
    IServiceRepository serviceRepository)
    : IControlledCommandHandler<CreateSubscriptionCommand, SubscriptionCreatedDto>
{
    public async Task<Result<SubscriptionCreatedDto>> HandleAsync(
        CreateSubscriptionCommand command,
        CancellationToken ct)
    {
        var businessId = SubscriptionBusinessId.Create(command.BusinessId);
        if (await subscriptionRepository.ExistsByBusinessIdAsync(businessId, ct))
        {
            return Error.Conflict("SUBSCRIPTION_BUSINESS_ID_EXISTS", $"Subscription '{businessId.Value}' already exists.");
        }

        var service = await serviceRepository.GetByIdAsync(command.ServiceId, ct);
        if (service is null)
        {
            return Error.NotFound("SERVICE_NOT_FOUND", "Target service was not found.");
        }

        var subscription = Subscription.Create(
            businessId,
            service.Id,
            command.PlanName,
            command.Cycle,
            command.ExpectedAmount,
            command.CurrencyCode);

        await subscriptionRepository.AddAsync(subscription, ct);

        return new SubscriptionCreatedDto(
            subscription.Id,
            subscription.BusinessId.Value,
            subscription.ServiceId,
            subscription.PlanName,
            subscription.Cycle.ToString(),
            subscription.ExpectedAmount,
            subscription.CurrencyCode,
            subscription.VerificationStatus.ToString(),
            subscription.RowVersion);
    }
}
