using EduQuest.Application.Abstractions.Billing;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Billing.PurchaseRequests;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Billing.PurchaseRequests.Commands;

/// <param name="ExpectedRowVersion">0 when saving details for the first time.</param>
public sealed record SavePurchaseRequestDetailsCommand(
    Guid SubscriptionId,
    string? CategoryName,
    string? SupplierName,
    string? SupplierAddress,
    VatStatus VatStatus,
    int? ReminderDays,
    int? RequestDays,
    bool CreateAutomatically,
    long ExpectedRowVersion,
    string IdempotencyKey) : IControlledCommand<PurchaseRequestDetailsDto>
{
    public string CommandName => "Billing.SavePurchaseRequestDetails";
    public string? TargetEntityType => nameof(PurchaseRequestProfile);
    public string? TargetEntityId => SubscriptionId.ToString();
}

public sealed class SavePurchaseRequestDetailsValidator : AbstractValidator<SavePurchaseRequestDetailsCommand>
{
    public SavePurchaseRequestDetailsValidator()
    {
        RuleFor(x => x.SubscriptionId).NotEmpty();
        RuleFor(x => x.CategoryName).MaximumLength(150);
        RuleFor(x => x.SupplierName).MaximumLength(150);
        RuleFor(x => x.SupplierAddress).MaximumLength(300);
        RuleFor(x => x.VatStatus).IsInEnum();
        RuleFor(x => x.ReminderDays).InclusiveBetween(0, PaymentTimingPolicy.MaxDays);
        RuleFor(x => x.RequestDays).InclusiveBetween(0, PaymentTimingPolicy.MaxDays);
        RuleFor(x => x.ExpectedRowVersion).GreaterThanOrEqualTo(0);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class SavePurchaseRequestDetailsHandler(
    ISubscriptionRepository subscriptionRepository,
    IServiceRepository serviceRepository,
    IPurchaseRequestProfileRepository profileRepository,
    IPurchaseRequestAutomation automation,
    TimeProvider timeProvider)
    : IControlledCommandHandler<SavePurchaseRequestDetailsCommand, PurchaseRequestDetailsDto>
{
    public async Task<Result<PurchaseRequestDetailsDto>> HandleAsync(
        SavePurchaseRequestDetailsCommand command,
        CancellationToken ct)
    {
        var today = PurchaseRequestReadiness.TodayInManila(timeProvider);
        var subscription = await subscriptionRepository.GetDueSummaryByIdAsync(command.SubscriptionId, today, ct);
        if (subscription is null)
        {
            return Error.NotFound("SUBSCRIPTION_NOT_FOUND", "Subscription was not found.");
        }

        var profile = await profileRepository.GetBySubscriptionIdAsync(command.SubscriptionId, ct);
        if ((profile?.RowVersion ?? 0) != command.ExpectedRowVersion)
        {
            return Error.Conflict(
                "OPTIMISTIC_CONCURRENCY_CONFLICT",
                "These details were changed by someone else. Reload and try again.");
        }

        var isNew = profile is null;
        if (profile is null)
        {
            profile = PurchaseRequestProfile.Create(command.SubscriptionId);
            await profileRepository.AddAsync(profile, ct);
        }

        var changed = profile.Update(
            command.CategoryName, command.SupplierName, command.SupplierAddress, command.VatStatus);
        changed |= profile.UpdateTiming(command.ReminderDays, command.RequestDays, command.CreateAutomatically);
        var rowVersion = !isNew && changed ? profile.RowVersion + 1 : profile.RowVersion;

        var service = await serviceRepository.GetByIdAsync(subscription.ServiceId, ct);
        return PurchaseRequestDetailsDto.From(subscription, profile, service?.ProviderVendor, today, automation.IsEnabled, rowVersion);
    }
}
