using EduQuest.Domain.Common;

namespace EduQuest.Domain.Billing.PurchaseRequests;

/// <summary>
/// Supplier and category details a purchase request needs but a subscription does not hold.
/// One per subscription. It never records or implies a payment.
/// </summary>
public sealed class PurchaseRequestProfile : AggregateRoot<Guid>
{
    private PurchaseRequestProfile(Guid id, Guid subscriptionId)
        : base(id) => SubscriptionId = subscriptionId;

    private PurchaseRequestProfile()
    {
    }

    public Guid SubscriptionId { get; private set; }
    public string? CategoryName { get; private set; }
    public string? SupplierName { get; private set; }
    public string? SupplierAddress { get; private set; }
    public VatStatus VatStatus { get; private set; }

    /// <summary>Days before the due date. Null follows the notification rule.</summary>
    public int? ReminderDays { get; private set; }

    /// <summary>Days before the due date. Null follows the reminder.</summary>
    public int? RequestDays { get; private set; }
    public bool CreateAutomatically { get; private set; }

    public static PurchaseRequestProfile Create(Guid subscriptionId)
    {
        if (subscriptionId == Guid.Empty)
        {
            throw new DomainException("SUBSCRIPTION_ID_REQUIRED", "Purchase request details must belong to a subscription.");
        }

        return new PurchaseRequestProfile(Guid.CreateVersion7(), subscriptionId);
    }

    /// <summary>Returns true when at least one value changed.</summary>
    public bool Update(string? categoryName, string? supplierName, string? supplierAddress, VatStatus vatStatus)
    {
        var next = (Clean(categoryName), Clean(supplierName), Clean(supplierAddress), vatStatus);
        if (next == (CategoryName, SupplierName, SupplierAddress, VatStatus))
        {
            return false;
        }

        (CategoryName, SupplierName, SupplierAddress, VatStatus) = next;
        return true;
    }

    /// <summary>Returns true when at least one value changed.</summary>
    public bool UpdateTiming(int? reminderDays, int? requestDays, bool createAutomatically)
    {
        if (!PaymentTimingPolicy.IsAllowed(reminderDays) || !PaymentTimingPolicy.IsAllowed(requestDays))
        {
            throw new DomainException("PAYMENT_TIMING_INVALID", $"Days must be between 0 and {PaymentTimingPolicy.MaxDays}.");
        }

        if ((reminderDays, requestDays, createAutomatically) == (ReminderDays, RequestDays, CreateAutomatically))
        {
            return false;
        }

        (ReminderDays, RequestDays, CreateAutomatically) = (reminderDays, requestDays, createAutomatically);
        return true;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
