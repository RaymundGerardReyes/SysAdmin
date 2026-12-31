using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Billing.PurchaseRequests.Queries;

public sealed record ListPurchaseRequestsQuery(Guid SubscriptionId) : IQuery<IReadOnlyList<PurchaseRequestDto>>
{
    public string QueryName => "Billing.ListPurchaseRequests";
    public string? TargetEntityType => nameof(Subscription);
    public string? TargetEntityId => SubscriptionId.ToString();
}

public sealed class ListPurchaseRequestsValidator : AbstractValidator<ListPurchaseRequestsQuery>
{
    public ListPurchaseRequestsValidator() => RuleFor(x => x.SubscriptionId).NotEmpty();
}

public sealed class ListPurchaseRequestsHandler(
    ISubscriptionRepository subscriptionRepository,
    IPurchaseRequestRepository purchaseRequestRepository)
    : IQueryHandler<ListPurchaseRequestsQuery, IReadOnlyList<PurchaseRequestDto>>
{
    public async Task<Result<IReadOnlyList<PurchaseRequestDto>>> HandleAsync(
        ListPurchaseRequestsQuery query,
        CancellationToken ct)
    {
        if (await subscriptionRepository.GetByIdAsync(query.SubscriptionId, ct) is null)
        {
            return Error.NotFound("SUBSCRIPTION_NOT_FOUND", "Subscription was not found.");
        }

        return Result<IReadOnlyList<PurchaseRequestDto>>.Success(
            await purchaseRequestRepository.ListBySubscriptionAsync(query.SubscriptionId, ct));
    }
}
