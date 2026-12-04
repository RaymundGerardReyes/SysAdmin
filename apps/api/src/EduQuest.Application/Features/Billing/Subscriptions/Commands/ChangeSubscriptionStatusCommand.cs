using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Billing.Subscriptions;

public sealed record ChangeSubscriptionStatusCommand(
    Guid SubscriptionId,
    SubscriptionStatus NewStatus,
    long ExpectedRowVersion,
    string AuditReason,
    string IdempotencyKey) : IControlledCommand<SubscriptionStatusChangedDto>
{
    public string CommandName => "Billing.ChangeSubscriptionStatus";
    public string? TargetEntityType => nameof(Subscription);
    public string? TargetEntityId => SubscriptionId.ToString();
}

public sealed record SubscriptionStatusChangedDto(
    Guid Id,
    string Status,
    long RowVersion);

public sealed class ChangeSubscriptionStatusValidator : AbstractValidator<ChangeSubscriptionStatusCommand>
{
    public ChangeSubscriptionStatusValidator()
    {
        RuleFor(x => x.SubscriptionId).NotEmpty();
        RuleFor(x => x.NewStatus).IsInEnum();
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.AuditReason).NotEmpty().MinimumLength(10).MaximumLength(500);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class ChangeSubscriptionStatusHandler(ISubscriptionRepository subscriptionRepository)
    : IControlledCommandHandler<ChangeSubscriptionStatusCommand, SubscriptionStatusChangedDto>
{
    public async Task<Result<SubscriptionStatusChangedDto>> HandleAsync(
        ChangeSubscriptionStatusCommand command,
        CancellationToken ct)
    {
        var subscription = await subscriptionRepository.GetByIdAsync(command.SubscriptionId, ct);
        if (subscription is null)
        {
            return Error.NotFound("SUBSCRIPTION_NOT_FOUND", "Subscription was not found.");
        }

        if (subscription.RowVersion != command.ExpectedRowVersion)
        {
            return Error.Conflict(
                "OPTIMISTIC_CONCURRENCY_CONFLICT",
                "Subscription was modified by another actor. Reload and retry.");
        }

        var prevStatus = subscription.Status;
        subscription.ChangeStatus(command.NewStatus, command.AuditReason);

        return new SubscriptionStatusChangedDto(
            subscription.Id,
            subscription.Status.ToString(),
            prevStatus == subscription.Status ? subscription.RowVersion : subscription.RowVersion + 1);
    }
}
