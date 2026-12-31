using EduQuest.Application.Abstractions.Billing;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Billing.PurchaseRequests.Queries;

public sealed record GetPurchaseRequestDetailsQuery(Guid SubscriptionId) : IQuery<PurchaseRequestDetailsDto>
{
    public string QueryName => "Billing.GetPurchaseRequestDetails";
    public string? TargetEntityType => nameof(Subscription);
    public string? TargetEntityId => SubscriptionId.ToString();
}

public sealed class GetPurchaseRequestDetailsValidator : AbstractValidator<GetPurchaseRequestDetailsQuery>
{
    public GetPurchaseRequestDetailsValidator() => RuleFor(x => x.SubscriptionId).NotEmpty();
}

public sealed class GetPurchaseRequestDetailsHandler(
    ISubscriptionRepository subscriptionRepository,
    IServiceRepository serviceRepository,
    IPurchaseRequestProfileRepository profileRepository,
    IPurchaseRequestAutomation automation,
    TimeProvider timeProvider)
    : IQueryHandler<GetPurchaseRequestDetailsQuery, PurchaseRequestDetailsDto>
{
    public async Task<Result<PurchaseRequestDetailsDto>> HandleAsync(
        GetPurchaseRequestDetailsQuery query,
        CancellationToken ct)
    {
        var today = PurchaseRequestReadiness.TodayInManila(timeProvider);
        var subscription = await subscriptionRepository.GetDueSummaryByIdAsync(query.SubscriptionId, today, ct);
        if (subscription is null)
        {
            return Error.NotFound("SUBSCRIPTION_NOT_FOUND", "Subscription was not found.");
        }

        var profile = await profileRepository.GetBySubscriptionIdAsync(query.SubscriptionId, ct);
        var service = await serviceRepository.GetByIdAsync(subscription.ServiceId, ct);
        return PurchaseRequestDetailsDto.From(
            subscription, profile, service?.ProviderVendor, today, automation.IsEnabled, profile?.RowVersion ?? 0);
    }
}
