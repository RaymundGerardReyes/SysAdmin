using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Billing.Subscriptions.Commands.UpdateVerifiedNextDue;

public sealed class UpdateVerifiedNextDueHandler(
    ISubscriptionRepository subscriptionRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<UpdateVerifiedNextDueCommand, SubscriptionDueVerifiedDto>
{
    public async Task<Result<SubscriptionDueVerifiedDto>> HandleAsync(
        UpdateVerifiedNextDueCommand command,
        CancellationToken ct)
    {
        var subscription = await subscriptionRepository.GetByIdAsync(command.SubscriptionId, ct);
        if (subscription is null)
        {
            return Error.NotFound("SUBSCRIPTION_NOT_FOUND", "Subscription was not found.");
        }

        if (subscription.RowVersion != command.ExpectedRowVersion)
        {
            return Error.Conflict("OPTIMISTIC_CONCURRENCY_CONFLICT", "Subscription modified by another actor. Reload and retry.");
        }

        var utcNow = timeProvider.GetUtcNow();
        subscription.UpdateVerifiedNextDue(
            command.VerifiedNextDueDate,
            command.VerificationStatus,
            actorContext.ActorId,
            command.VerificationNotes,
            utcNow);

        var calculatedStatus = BillingDueStatusCalculator.Calculate(
            DateOnly.FromDateTime(utcNow.UtcDateTime),
            subscription.VerifiedNextDueDate,
            subscription.VerificationStatus,
            subscription.Status);

        return new SubscriptionDueVerifiedDto(
            subscription.Id,
            command.VerifiedNextDueDate,
            subscription.VerificationStatus.ToString(),
            calculatedStatus.ToString(),
            subscription.RowVersion + 1);
    }
}
