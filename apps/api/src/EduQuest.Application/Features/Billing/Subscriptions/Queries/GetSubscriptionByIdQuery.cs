using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Billing.Subscriptions;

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
