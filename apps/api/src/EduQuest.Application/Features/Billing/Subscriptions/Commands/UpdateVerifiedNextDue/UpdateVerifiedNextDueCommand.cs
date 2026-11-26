using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Domain.Billing.Subscriptions;
using FluentValidation;

namespace EduQuest.Application.Features.Billing.Subscriptions.Commands.UpdateVerifiedNextDue;

public sealed record UpdateVerifiedNextDueCommand(
    Guid SubscriptionId,
    DateOnly VerifiedNextDueDate,
    BillingVerificationStatus VerificationStatus,
    string? VerificationNotes,
    long ExpectedRowVersion,
    string IdempotencyKey)
    : IControlledCommand<SubscriptionDueVerifiedDto>
{
    public string CommandName => "Billing.UpdateVerifiedNextDue";
    public string? TargetEntityType => nameof(Subscription);
    public string? TargetEntityId => SubscriptionId.ToString();
}

public sealed record SubscriptionDueVerifiedDto(
    Guid SubscriptionId,
    DateOnly VerifiedNextDueDate,
    string VerificationStatus,
    string CalculatedDueStatus,
    long RowVersion);

public sealed class UpdateVerifiedNextDueValidator : AbstractValidator<UpdateVerifiedNextDueCommand>
{
    public UpdateVerifiedNextDueValidator()
    {
        RuleFor(x => x.SubscriptionId).NotEmpty();
        RuleFor(x => x.VerificationNotes).MaximumLength(500);
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}
