using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Domain.Billing.Subscriptions;
using FluentValidation;

namespace EduQuest.Application.Features.Billing.Subscriptions.Commands.CreateSubscription;

public sealed record CreateSubscriptionCommand(
    string BusinessId,
    Guid ServiceId,
    string PlanName,
    BillingCycle Cycle,
    decimal ExpectedAmount,
    string CurrencyCode,
    string IdempotencyKey)
    : IControlledCommand<SubscriptionCreatedDto>
{
    public string CommandName => "Billing.CreateSubscription";
    public string? TargetEntityType => nameof(Subscription);
}

public sealed record SubscriptionCreatedDto(
    Guid Id,
    string BusinessId,
    Guid ServiceId,
    string PlanName,
    string Cycle,
    decimal ExpectedAmount,
    string CurrencyCode,
    string VerificationStatus,
    long RowVersion);

public sealed class CreateSubscriptionValidator : AbstractValidator<CreateSubscriptionCommand>
{
    public CreateSubscriptionValidator()
    {
        RuleFor(x => x.BusinessId).NotEmpty().MaximumLength(32);
        RuleFor(x => x.ServiceId).NotEmpty();
        RuleFor(x => x.PlanName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.ExpectedAmount).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.CurrencyCode).NotEmpty().Length(3);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}
