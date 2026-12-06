using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Billing.Subscriptions.Commands.CreateSubscription;

public sealed class CreateSubscriptionHandler(
    ISubscriptionRepository subscriptionRepository,
    IServiceRepository serviceRepository,
    IApplicationUserRepository userRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<CreateSubscriptionCommand, SubscriptionCreatedDto>
{
    public async Task<Result<SubscriptionCreatedDto>> HandleAsync(
        CreateSubscriptionCommand command,
        CancellationToken ct)
    {
        var businessId = string.IsNullOrWhiteSpace(command.BusinessId)
            ? await subscriptionRepository.NextBusinessIdAsync(ct)
            : SubscriptionBusinessId.Create(command.BusinessId);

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

        return new SubscriptionCreatedDto(
            subscription.Id,
            subscription.BusinessId.Value,
            subscription.ServiceId,
            subscription.PlanName,
            subscription.Cycle.ToString(),
            subscription.ExpectedAmount,
            subscription.CurrencyCode,
            subscription.VerificationStatus.ToString(),
            subscription.RowVersion,
            createdByActorId,
            createdByDisplayName,
            timeProvider.GetUtcNow());
    }
}
