using EduQuest.Application.Abstractions.Billing;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Billing.PurchaseRequests;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.ZohoExpense;

/// <summary>Takes one request through: claim, look up, create once, submit.</summary>
public sealed class ZohoPurchaseRequestSender(
    IServiceScopeFactory scopeFactory,
    PurchaseRequestStore store,
    IZohoExpenseClient zoho,
    IRenewalSummaryRenderer renderer,
    IOptions<ZohoExpenseOptions> options,
    TimeProvider timeProvider)
{
    private readonly ZohoExpenseOptions _options = options.Value;

    public async Task SendAsync(Guid id, DateOnly today, CancellationToken ct)
    {
        var cancelReason = await FindReasonToStopAsync(id, ct);
        var request = await store.ChangeAsync(id, "Billing.StartPurchaseRequest", null, r =>
        {
            if (!r.CanBeClaimed(timeProvider.GetUtcNow())) return false;
            if (r.Status == PurchaseRequestStatus.Planned && cancelReason is not null) r.Cancel(cancelReason);
            else if (r.Status == PurchaseRequestStatus.Planned && r.DueDate < today) r.Hold("The due date passed before this was sent.");
            else r.Claim(timeProvider.GetUtcNow(), TimeSpan.FromSeconds(_options.LeaseSeconds));
            return true;
        }, ct);

        if (request?.Status is PurchaseRequestStatus.Sending or PurchaseRequestStatus.Checking)
            request = await CreateAsync(request, today, ct);
        if (request?.Status == PurchaseRequestStatus.Created)
            await SubmitAsync(request, ct);
    }

    private async Task<PurchaseRequest?> CreateAsync(PurchaseRequest request, DateOnly today, CancellationToken ct)
    {
        var found = await zoho.FindByReferenceAsync(request.Reference, ct);
        if (found is { Outcome: ZohoOutcome.Ok, Value: { } existing })
            return await SaveAsync(request, r => r.MarkCreated(existing.Id, existing.Number), ct);
        if (found.Outcome != ZohoOutcome.Ok)
            return await SaveAsync(request, r => TryLater(r, found), ct);
        if (request.Status == PurchaseRequestStatus.Checking)
            return await SaveAsync(request, r => r.Hold(
                "Zoho did not confirm this request and it was not found there. Check Zoho, then try again."), ct);

        if (!_options.CategoryIds.TryGetValue(request.CategoryName, out var categoryId))
            return await SaveAsync(request, r => r.Fail($"The category \"{r.CategoryName}\" is not known in Zoho."), ct);
        if (!_options.CurrencyIds.TryGetValue(request.CurrencyCode, out var currencyId))
            return await SaveAsync(request, r => r.Fail($"The currency {r.CurrencyCode} is not known in Zoho."), ct);

        var created = await zoho.CreateAsync(
            ZohoPurchaseRequestContent.Build(request, categoryId, currencyId, renderer, today), ct);
        return await SaveAsync(request, r =>
        {
            switch (created.Outcome)
            {
                case ZohoOutcome.Ok:
                    r.MarkCreated(created.Value!.Id, created.Value.Number);
                    break;
                case ZohoOutcome.Rejected:
                    r.Fail(created.Message!);
                    break;
                case ZohoOutcome.Unknown:
                    r.MarkUnknown($"{created.Message} Checking whether the request was saved.", Later(null));
                    break;
                default:
                    TryLater(r, created);
                    break;
            }
        }, ct);
    }

    private async Task SubmitAsync(PurchaseRequest request, CancellationToken ct)
    {
        // After an earlier attempt it may already be submitted, and submitting twice would be refused.
        var current = await zoho.FindByReferenceAsync(request.Reference, ct);
        var isAlreadySubmitted = current is { Outcome: ZohoOutcome.Ok, Value.Status: { } status } &&
            !string.Equals(status, "draft", StringComparison.OrdinalIgnoreCase);
        var submitted = isAlreadySubmitted ? current : await zoho.SubmitAsync(request.ZohoRequestId!, ct);
        await SaveAsync(request, r =>
        {
            if (submitted.Outcome == ZohoOutcome.Ok) r.MarkSubmitted();
            else if (submitted.Outcome == ZohoOutcome.Rejected) r.Fail($"Created but not submitted. {submitted.Message}");
            else TryLater(r, submitted);
        }, ct);
    }

    private void TryLater(PurchaseRequest request, ZohoResult<ZohoPurchaseRequest> result)
    {
        if (result.Outcome is ZohoOutcome.SignInNeeded or ZohoOutcome.Rejected || request.AttemptCount >= _options.MaxAttempts)
            request.Hold(result.Message!);
        else
            request.PostponeUntil(Later(result.RetryAfter), $"{result.Message} Trying again.");
    }

    private DateTimeOffset Later(TimeSpan? asked)
    {
        var wait = TimeSpan.FromSeconds(_options.RetryDelaySeconds);
        return timeProvider.GetUtcNow() + (asked > wait ? asked.Value : wait);
    }

    /// <summary>The version check stops a slow worker from overwriting whoever took over.</summary>
    private Task<PurchaseRequest?> SaveAsync(PurchaseRequest request, Action<PurchaseRequest> change, CancellationToken ct) =>
        store.ChangeAsync(request.Id, "Billing.UpdatePurchaseRequest", request.RowVersion, r =>
        {
            change(r);
            return true;
        }, ct);

    private async Task<string?> FindReasonToStopAsync(Guid id, CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var request = await scope.ServiceProvider.GetRequiredService<IPurchaseRequestRepository>().GetByIdAsync(id, ct);
        var source = await scope.ServiceProvider.GetRequiredService<IPaymentsDueReader>().ReadAsync(ct);
        var bill = source.Bills.FirstOrDefault(b => b.Subscription.Id == request?.SubscriptionId);

        if (bill is null) return "The subscription is no longer active or its due date is not verified.";
        if (bill.Request?.Id != id) return "The due date was changed.";
        if (bill.IsPaid) return "This bill is already paid.";
        return bill.Profile?.CreateAutomatically == true ? null : "Automatic requests were turned off.";
    }
}
