using EduQuest.Application.Abstractions.Billing;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Billing.PurchaseRequests;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Billing.PurchaseRequests.Queries;

public sealed record PreviewRenewalSummaryQuery(Guid SubscriptionId) : IQuery<RenewalSummaryFile>
{
    public string QueryName => "Billing.PreviewRenewalSummary";
    public string? TargetEntityType => nameof(Subscription);
    public string? TargetEntityId => SubscriptionId.ToString();
}

public sealed record RenewalSummaryFile(string FileName, byte[] Content);

public sealed class PreviewRenewalSummaryValidator : AbstractValidator<PreviewRenewalSummaryQuery>
{
    public PreviewRenewalSummaryValidator() => RuleFor(x => x.SubscriptionId).NotEmpty();
}

public sealed class PreviewRenewalSummaryHandler(
    ISubscriptionRepository subscriptionRepository,
    IPurchaseRequestProfileRepository profileRepository,
    IRenewalSummaryRenderer renderer,
    TimeProvider timeProvider)
    : IQueryHandler<PreviewRenewalSummaryQuery, RenewalSummaryFile>
{
    public async Task<Result<RenewalSummaryFile>> HandleAsync(PreviewRenewalSummaryQuery query, CancellationToken ct)
    {
        var today = PurchaseRequestReadiness.TodayInManila(timeProvider);
        var subscription = await subscriptionRepository.GetDueSummaryByIdAsync(query.SubscriptionId, today, ct);
        if (subscription is null)
        {
            return Error.NotFound("SUBSCRIPTION_NOT_FOUND", "Subscription was not found.");
        }

        if (!PurchaseRequestReadiness.HasVerifiedDueDate(subscription) || subscription.ExpectedAmount <= 0m)
        {
            return Error.BusinessRule(
                "RENEWAL_SUMMARY_NOT_READY",
                "Verify the next due date and enter the expected amount before opening the renewal summary.");
        }

        var dueDate = subscription.VerifiedNextDueDate!.Value;
        var period = RenewalSchedule.ExpectedPeriod(dueDate, Enum.Parse<BillingCycle>(subscription.Cycle));
        var profile = await profileRepository.GetBySubscriptionIdAsync(query.SubscriptionId, ct);
        var reference = RenewalSchedule.ReferenceFor(subscription.BusinessId, dueDate);

        var content = renderer.Render(new RenewalSummaryDocument(
            reference,
            today,
            subscription.ServiceName,
            subscription.PlanName,
            subscription.Cycle == nameof(BillingCycle.OneTime) ? "One time" : subscription.Cycle,
            decimal.Round(subscription.ExpectedAmount, 2, MidpointRounding.AwayFromZero),
            subscription.CurrencyCode,
            dueDate,
            period?.StartDate,
            period?.EndDate,
            profile?.CategoryName,
            profile?.SupplierName,
            profile?.SupplierAddress,
            profile?.VatStatus switch
            {
                VatStatus.Vat => "VAT",
                VatStatus.NonVat => "Non-VAT",
                _ => "Not set"
            }));

        return new RenewalSummaryFile($"{reference}-renewal-summary.pdf", content);
    }
}
