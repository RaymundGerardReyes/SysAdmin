using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Billing.PurchaseRequests;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Billing.PurchaseRequests.Commands;

public sealed record RetryPurchaseRequestCommand(
    Guid PurchaseRequestId,
    long ExpectedRowVersion,
    string IdempotencyKey) : IControlledCommand<PurchaseRequestRetriedDto>
{
    public string CommandName => "Billing.RetryPurchaseRequest";
    public string? TargetEntityType => nameof(PurchaseRequest);
    public string? TargetEntityId => PurchaseRequestId.ToString();
}

public sealed record PurchaseRequestRetriedDto(Guid Id, string Status, long RowVersion);

public sealed class RetryPurchaseRequestValidator : AbstractValidator<RetryPurchaseRequestCommand>
{
    public RetryPurchaseRequestValidator()
    {
        RuleFor(x => x.PurchaseRequestId).NotEmpty();
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

/// <summary>Only puts the request back in line. The worker sends it, after looking it up in Zoho.</summary>
public sealed class RetryPurchaseRequestHandler(
    IPurchaseRequestRepository purchaseRequestRepository,
    ISubscriptionRepository subscriptionRepository,
    IPurchaseRequestProfileRepository profileRepository,
    TimeProvider timeProvider)
    : IControlledCommandHandler<RetryPurchaseRequestCommand, PurchaseRequestRetriedDto>
{
    public async Task<Result<PurchaseRequestRetriedDto>> HandleAsync(
        RetryPurchaseRequestCommand command,
        CancellationToken ct)
    {
        var request = await purchaseRequestRepository.GetByIdAsync(command.PurchaseRequestId, ct);
        if (request is null)
        {
            return Error.NotFound("PURCHASE_REQUEST_NOT_FOUND", "Purchase request was not found.");
        }

        if (request.RowVersion != command.ExpectedRowVersion)
        {
            return Error.Conflict(
                "OPTIMISTIC_CONCURRENCY_CONFLICT",
                "This request was changed by someone else. Reload and try again.");
        }

        if (!request.CanRetry)
        {
            return Error.BusinessRule("PURCHASE_REQUEST_NOT_RETRYABLE", "Only a failed or held request can be sent again.");
        }

        var today = PurchaseRequestReadiness.TodayInManila(timeProvider);
        var subscription = await subscriptionRepository.GetDueSummaryByIdAsync(request.SubscriptionId, today, ct);
        var profile = await profileRepository.GetBySubscriptionIdAsync(request.SubscriptionId, ct);
        if (subscription is null || profile is not { CreateAutomatically: true, CategoryName: not null, SupplierName: not null })
        {
            return Error.BusinessRule(
                "PURCHASE_REQUEST_NOT_READY",
                "Enter the category and supplier, and turn on automatic requests, before trying again.");
        }

        // A later bill may already have a new amount, so take it only while this is still the current bill.
        var amount = subscription.VerifiedNextDueDate == request.DueDate ? subscription.ExpectedAmount : request.Amount;
        request.Retry(new PurchaseRequestBill(
            subscription.ServiceName,
            subscription.PlanName,
            Enum.Parse<BillingCycle>(subscription.Cycle),
            amount,
            subscription.CurrencyCode,
            profile.CategoryName,
            profile.SupplierName,
            profile.SupplierAddress,
            profile.VatStatus));

        return new PurchaseRequestRetriedDto(request.Id, request.Status.ToString(), request.RowVersion + 1);
    }
}
