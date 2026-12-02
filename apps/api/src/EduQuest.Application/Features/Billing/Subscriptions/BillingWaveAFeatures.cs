using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Billing.Subscriptions;

// 1. GetSubscriptionById
public sealed record GetSubscriptionByIdQuery(Guid SubscriptionId) : IQuery<SubscriptionDueSummaryDto>
{
    public string QueryName => "Billing.GetSubscriptionById";
    public string? TargetEntityType => nameof(Subscription);
    public string? TargetEntityId => SubscriptionId.ToString();
}

public sealed class GetSubscriptionByIdValidator : AbstractValidator<GetSubscriptionByIdQuery>
{
    public GetSubscriptionByIdValidator()
    {
        RuleFor(x => x.SubscriptionId).NotEmpty();
    }
}

public sealed class GetSubscriptionByIdHandler(
    ISubscriptionRepository subscriptionRepository,
    TimeProvider timeProvider)
    : IQueryHandler<GetSubscriptionByIdQuery, SubscriptionDueSummaryDto>
{
    public async Task<Result<SubscriptionDueSummaryDto>> HandleAsync(
        GetSubscriptionByIdQuery query,
        CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var dto = await subscriptionRepository.GetDueSummaryByIdAsync(query.SubscriptionId, today, ct);
        return dto is not null
            ? dto
            : Error.NotFound("SUBSCRIPTION_NOT_FOUND", "Subscription was not found.");
    }
}

// 2. UpdateSubscription
public sealed record UpdateSubscriptionCommand(
    Guid SubscriptionId,
    string PlanName,
    BillingCycle Cycle,
    decimal ExpectedAmount,
    string CurrencyCode,
    long ExpectedRowVersion,
    string IdempotencyKey) : IControlledCommand<SubscriptionUpdatedDto>
{
    public string CommandName => "Billing.UpdateSubscription";
    public string? TargetEntityType => nameof(Subscription);
    public string? TargetEntityId => SubscriptionId.ToString();
}

public sealed record SubscriptionUpdatedDto(
    Guid Id,
    string PlanName,
    string Cycle,
    decimal ExpectedAmount,
    string CurrencyCode,
    string VerificationStatus,
    long RowVersion);

public sealed class UpdateSubscriptionValidator : AbstractValidator<UpdateSubscriptionCommand>
{
    public UpdateSubscriptionValidator()
    {
        RuleFor(x => x.SubscriptionId).NotEmpty();
        RuleFor(x => x.PlanName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Cycle).IsInEnum();
        RuleFor(x => x.ExpectedAmount).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.CurrencyCode).NotEmpty().Length(3);
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class UpdateSubscriptionHandler(ISubscriptionRepository subscriptionRepository)
    : IControlledCommandHandler<UpdateSubscriptionCommand, SubscriptionUpdatedDto>
{
    public async Task<Result<SubscriptionUpdatedDto>> HandleAsync(
        UpdateSubscriptionCommand command,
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

        var prevPlanName = subscription.PlanName;
        var prevCycle = subscription.Cycle;
        var prevAmount = subscription.ExpectedAmount;
        var prevCurrency = subscription.CurrencyCode;
        var prevVerification = subscription.VerificationStatus;

        subscription.UpdatePlanDetails(
            command.PlanName,
            command.Cycle,
            command.ExpectedAmount,
            command.CurrencyCode);

        var hasChanges =
            !string.Equals(prevPlanName, subscription.PlanName, StringComparison.Ordinal) ||
            prevCycle != subscription.Cycle ||
            prevAmount != subscription.ExpectedAmount ||
            !string.Equals(prevCurrency, subscription.CurrencyCode, StringComparison.Ordinal) ||
            prevVerification != subscription.VerificationStatus;

        return new SubscriptionUpdatedDto(
            subscription.Id,
            subscription.PlanName,
            subscription.Cycle.ToString(),
            subscription.ExpectedAmount,
            subscription.CurrencyCode,
            subscription.VerificationStatus.ToString(),
            hasChanges ? subscription.RowVersion + 1 : subscription.RowVersion);
    }
}
