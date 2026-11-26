using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Billing.Subscriptions;

namespace EduQuest.Application.Features.Billing.Subscriptions.Queries.GetSubscriptionDueSummary;

public sealed record GetSubscriptionDueSummaryQuery(Guid? SubscriptionId = null, Guid? ServiceId = null)
    : IQuery<IReadOnlyList<SubscriptionDueSummaryDto>>
{
    public string QueryName => "Billing.GetSubscriptionDueSummary";
    public string? TargetEntityType => nameof(Subscription);
    public string? TargetEntityId => SubscriptionId?.ToString();
}
