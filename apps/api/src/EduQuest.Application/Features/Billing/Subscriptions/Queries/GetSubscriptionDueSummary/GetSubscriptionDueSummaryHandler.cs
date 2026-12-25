using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Billing.Subscriptions.Queries.GetSubscriptionDueSummary;

public sealed class GetSubscriptionDueSummaryHandler(
    ISubscriptionRepository subscriptionRepository,
    TimeProvider timeProvider)
    : IQueryHandler<GetSubscriptionDueSummaryQuery, IReadOnlyList<SubscriptionDueSummaryDto>>
{
    public async Task<Result<IReadOnlyList<SubscriptionDueSummaryDto>>> HandleAsync(
        GetSubscriptionDueSummaryQuery query,
        CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

        if (query.SubscriptionId.HasValue)
        {
            var single = await subscriptionRepository.GetDueSummaryByIdAsync(query.SubscriptionId.Value, today, ct);
            return single is null
                ? Error.NotFound("SUBSCRIPTION_NOT_FOUND", "Subscription was not found.")
                : Result<IReadOnlyList<SubscriptionDueSummaryDto>>.Success([single]);
        }

        var items = await subscriptionRepository.ListDueSummariesAsync(query.ServiceId, status: null, today, ct);
        return Result<IReadOnlyList<SubscriptionDueSummaryDto>>.Success(items);
    }
}
