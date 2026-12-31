using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Common;

namespace EduQuest.Domain.Billing.PurchaseRequests;

/// <summary>One purchase request for one bill. It never records or implies a payment.</summary>
public sealed class PurchaseRequest : AggregateRoot<Guid>
{
    private PurchaseRequest(Guid id)
        : base(id)
    {
    }

    private PurchaseRequest()
    {
    }

    public string BusinessId { get; private set; } = string.Empty;
    public Guid SubscriptionId { get; private set; }
    public DateOnly DueDate { get; private set; }
    public string PeriodKey { get; private set; } = string.Empty;
    public string Reference { get; private set; } = string.Empty;

    public string ServiceName { get; private set; } = string.Empty;
    public string PlanName { get; private set; } = string.Empty;
    public BillingCycle Cycle { get; private set; }
    public decimal Amount { get; private set; }
    public string CurrencyCode { get; private set; } = string.Empty;
    public string CategoryName { get; private set; } = string.Empty;
    public string SupplierName { get; private set; } = string.Empty;
    public string? SupplierAddress { get; private set; }
    public VatStatus VatStatus { get; private set; }

    public PurchaseRequestStatus Status { get; private set; }
    public string? ZohoRequestId { get; private set; }
    public string? ZohoRequestNumber { get; private set; }
    public string? StatusReason { get; private set; }
    public int AttemptCount { get; private set; }
    public DateTimeOffset? NextAttemptAtUtc { get; private set; }
    public DateTimeOffset? LeaseUntilUtc { get; private set; }

    public bool CanRetry => Status is PurchaseRequestStatus.Failed or PurchaseRequestStatus.Held;

    public static string BusinessIdFor(long sequence) => $"PRQ-{sequence:D5}";

    public static PurchaseRequest Plan(
        string businessId, Guid subscriptionId, string subscriptionBusinessId, DateOnly dueDate, PurchaseRequestBill bill)
    {
        var request = new PurchaseRequest(Guid.CreateVersion7())
        {
            BusinessId = businessId,
            SubscriptionId = subscriptionId,
            DueDate = dueDate,
            PeriodKey = RenewalSchedule.PeriodKeyFor(dueDate, bill.Cycle),
            Reference = RenewalSchedule.ReferenceFor(subscriptionBusinessId, dueDate),
            Status = PurchaseRequestStatus.Planned
        };
        request.TakeCopy(bill);
        return request;
    }

    public bool CanBeClaimed(DateTimeOffset now) =>
        Status is PurchaseRequestStatus.Planned or PurchaseRequestStatus.Sending
            or PurchaseRequestStatus.Checking or PurchaseRequestStatus.Created &&
        (NextAttemptAtUtc is null || NextAttemptAtUtc <= now) &&
        (LeaseUntilUtc is null || LeaseUntilUtc <= now);

    /// <summary>Must be saved before any network call, so a crash is noticed and looked up.</summary>
    public void Claim(DateTimeOffset now, TimeSpan lease)
    {
        if (!CanBeClaimed(now))
            throw new DomainException("PURCHASE_REQUEST_NOT_CLAIMABLE", "This purchase request cannot be sent now.");

        if (Status == PurchaseRequestStatus.Planned) Status = PurchaseRequestStatus.Sending;
        AttemptCount++;
        LeaseUntilUtc = now + lease;
        NextAttemptAtUtc = null;
    }

    public void MarkCreated(string zohoRequestId, string? zohoRequestNumber)
    {
        Require(PurchaseRequestStatus.Sending, PurchaseRequestStatus.Checking);
        ZohoRequestId = zohoRequestId;
        ZohoRequestNumber = zohoRequestNumber;
        AttemptCount = 0;
        Move(PurchaseRequestStatus.Created, null, null);
    }

    public void MarkSubmitted()
    {
        Require(PurchaseRequestStatus.Created);
        Move(PurchaseRequestStatus.Submitted, null, null);
    }

    public void MarkUnknown(string reason, DateTimeOffset nextAttempt)
    {
        Require(PurchaseRequestStatus.Sending, PurchaseRequestStatus.Checking);
        Move(PurchaseRequestStatus.Checking, reason, nextAttempt);
    }

    /// <summary>Nothing changed in Zoho, so the same step is tried again later.</summary>
    public void PostponeUntil(DateTimeOffset nextAttempt, string reason)
    {
        Require(PurchaseRequestStatus.Sending, PurchaseRequestStatus.Checking, PurchaseRequestStatus.Created);
        Move(Status == PurchaseRequestStatus.Sending ? PurchaseRequestStatus.Planned : Status, reason, nextAttempt);
    }

    public void Hold(string reason)
    {
        Require(PurchaseRequestStatus.Planned, PurchaseRequestStatus.Sending,
            PurchaseRequestStatus.Checking, PurchaseRequestStatus.Created);
        Move(PurchaseRequestStatus.Held, reason, null);
    }

    public void Fail(string reason)
    {
        Require(PurchaseRequestStatus.Sending, PurchaseRequestStatus.Created);
        Move(PurchaseRequestStatus.Failed, reason, null);
    }

    public void Cancel(string reason)
    {
        Require(PurchaseRequestStatus.Planned);
        Move(PurchaseRequestStatus.Cancelled, reason, null);
    }

    /// <summary>Once Zoho has the request only the submit step is repeated.</summary>
    public void Retry(PurchaseRequestBill bill)
    {
        Require(PurchaseRequestStatus.Failed, PurchaseRequestStatus.Held);
        AttemptCount = 0;
        if (ZohoRequestId is null) TakeCopy(bill);
        Move(ZohoRequestId is null ? PurchaseRequestStatus.Planned : PurchaseRequestStatus.Created, null, null);
    }

    private void TakeCopy(PurchaseRequestBill bill)
    {
        ServiceName = bill.ServiceName;
        PlanName = bill.PlanName;
        Cycle = bill.Cycle;
        Amount = decimal.Round(bill.Amount, 2, MidpointRounding.AwayFromZero);
        CurrencyCode = bill.CurrencyCode;
        CategoryName = bill.CategoryName;
        SupplierName = bill.SupplierName;
        SupplierAddress = bill.SupplierAddress;
        VatStatus = bill.VatStatus;
    }

    private void Move(PurchaseRequestStatus status, string? reason, DateTimeOffset? nextAttempt)
    {
        Status = status;
        StatusReason = reason is { Length: > 500 } ? reason[..500] : reason;
        NextAttemptAtUtc = nextAttempt;
        LeaseUntilUtc = null;
    }

    private void Require(params ReadOnlySpan<PurchaseRequestStatus> allowed)
    {
        if (!allowed.Contains(Status))
            throw new DomainException("PURCHASE_REQUEST_STATE_INVALID", $"A {Status} purchase request cannot do this.");
    }
}
