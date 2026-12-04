using EduQuest.Domain.Common;

namespace EduQuest.Domain.Billing.Subscriptions;

public sealed class Subscription : AggregateRoot<Guid>
{
    private Subscription(
        Guid id,
        SubscriptionBusinessId businessId,
        Guid serviceId,
        string planName,
        BillingCycle cycle,
        decimal expectedAmount,
        string currencyCode,
        SubscriptionStatus status)
        : base(id)
    {
        BusinessId = businessId;
        ServiceId = serviceId;
        PlanName = planName;
        Cycle = cycle;
        ExpectedAmount = expectedAmount;
        CurrencyCode = currencyCode;
        Status = status;
        VerificationStatus = BillingVerificationStatus.Unverified;
    }

    private Subscription()
    {
        BusinessId = default!;
        PlanName = string.Empty;
        CurrencyCode = "PHP";
    }

    public SubscriptionBusinessId BusinessId { get; private set; }
    public Guid ServiceId { get; private set; }
    public string PlanName { get; private set; }
    public BillingCycle Cycle { get; private set; }
    public decimal ExpectedAmount { get; private set; }
    public string CurrencyCode { get; private set; }
    public SubscriptionStatus Status { get; private set; }
    public BillingVerificationStatus VerificationStatus { get; private set; }
    public DateOnly? VerifiedNextDueDate { get; private set; }
    public DateTimeOffset? VerifiedAtUtc { get; private set; }
    public string? VerifiedByActorId { get; private set; }
    public string? VerificationNotes { get; private set; }

    public static Subscription Create(
        SubscriptionBusinessId businessId,
        Guid serviceId,
        string planName,
        BillingCycle cycle,
        decimal expectedAmount,
        string currencyCode,
        SubscriptionStatus initialStatus = SubscriptionStatus.Active)
    {
        if (serviceId == Guid.Empty)
        {
            throw new DomainException("SERVICE_ID_REQUIRED", "Subscription must reference an existing Service.");
        }

        if (string.IsNullOrWhiteSpace(planName))
        {
            throw new DomainException("SUBSCRIPTION_PLAN_REQUIRED", "Subscription plan name is required.");
        }

        if (expectedAmount < 0m)
        {
            throw new DomainException("SUBSCRIPTION_AMOUNT_INVALID", "Expected amount cannot be negative.");
        }

        var normalizedCurrency = NormalizeCurrencyCode(currencyCode);

        return new Subscription(
            Guid.CreateVersion7(),
            businessId,
            serviceId,
            planName.Trim(),
            cycle,
            decimal.Round(expectedAmount, 4, MidpointRounding.AwayFromZero),
            normalizedCurrency,
            initialStatus);
    }

    public void UpdateVerifiedNextDue(
        DateOnly nextDueDate,
        BillingVerificationStatus verificationStatus,
        string verifiedByActorId,
        string? notes,
        DateTimeOffset utcNow)
    {
        if (string.IsNullOrWhiteSpace(verifiedByActorId))
        {
            throw new DomainException("VERIFIER_ACTOR_REQUIRED", "Verifier actor ID is required.");
        }

        VerifiedNextDueDate = nextDueDate;
        VerificationStatus = verificationStatus;
        VerifiedByActorId = verifiedByActorId.Trim();
        VerifiedAtUtc = utcNow;
        VerificationNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

        RaiseDomainEvent(new SubscriptionDueVerifiedDomainEvent(
            Id,
            BusinessId.Value,
            nextDueDate,
            verificationStatus,
            VerifiedByActorId,
            utcNow));
    }

    public void EnsureEligibleForPayment()
    {
        if (Status != SubscriptionStatus.Active)
        {
            throw new DomainException(
                "SUBSCRIPTION_NOT_ACTIVE",
                $"Subscription '{BusinessId.Value}' is '{Status}' and cannot accept new payments.");
        }

        CheckRule(new UnverifiedDueDateCannotBeMarkedPaidRule(VerificationStatus, VerifiedNextDueDate));
    }

    public void UpdatePlanDetails(
        string planName,
        BillingCycle cycle,
        decimal expectedAmount,
        string currencyCode)
    {
        if (string.IsNullOrWhiteSpace(planName))
        {
            throw new DomainException("SUBSCRIPTION_PLAN_REQUIRED", "Subscription plan name is required.");
        }

        if (expectedAmount < 0m)
        {
            throw new DomainException("SUBSCRIPTION_AMOUNT_INVALID", "Expected amount cannot be negative.");
        }

        var normalizedCurrency = NormalizeCurrencyCode(currencyCode);
        var cycleChanged = Cycle != cycle;

        PlanName = planName.Trim();
        Cycle = cycle;
        ExpectedAmount = decimal.Round(expectedAmount, 4, MidpointRounding.AwayFromZero);
        CurrencyCode = normalizedCurrency;

        if (cycleChanged && VerificationStatus == BillingVerificationStatus.Verified)
        {
            VerificationStatus = BillingVerificationStatus.Unverified;
        }
    }

    public void ChangeStatus(SubscriptionStatus newStatus, string auditReason)
    {
        if (string.IsNullOrWhiteSpace(auditReason))
        {
            throw new DomainException("SUBSCRIPTION_STATUS_REASON_REQUIRED", "An explicit audit reason is required to change subscription status.");
        }

        if (Status == SubscriptionStatus.Cancelled && newStatus != SubscriptionStatus.Cancelled)
        {
            throw new DomainException(
                "SUBSCRIPTION_CANCELLED_TERMINAL",
                $"Subscription '{BusinessId.Value}' is Cancelled and cannot transition to '{newStatus}'.");
        }

        Status = newStatus;
    }

    public void RestorePlanDetails(
        string planName,
        BillingCycle cycle,
        decimal expectedAmount,
        string currencyCode,
        SubscriptionStatus status)
    {
        if (string.IsNullOrWhiteSpace(planName))
        {
            throw new DomainException("SUBSCRIPTION_PLAN_REQUIRED", "Subscription plan name is required.");
        }

        if (expectedAmount < 0m)
        {
            throw new DomainException("SUBSCRIPTION_AMOUNT_INVALID", "Expected amount cannot be negative.");
        }

        PlanName = planName.Trim();
        Cycle = cycle;
        ExpectedAmount = decimal.Round(expectedAmount, 4, MidpointRounding.AwayFromZero);
        CurrencyCode = NormalizeCurrencyCode(currencyCode);
        Status = status;
    }

    private static string NormalizeCurrencyCode(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || raw.Trim().Length != 3 || !raw.Trim().All(char.IsLetter))
        {
            throw new DomainException("CURRENCY_CODE_INVALID", "Currency code must be a 3-letter ISO-4217 code (e.g., PHP, USD).");
        }

        return raw.Trim().ToUpperInvariant();
    }
}
