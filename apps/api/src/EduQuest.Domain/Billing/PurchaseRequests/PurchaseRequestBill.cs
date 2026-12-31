using EduQuest.Domain.Billing.Subscriptions;

namespace EduQuest.Domain.Billing.PurchaseRequests;

/// <summary>Copy of the bill taken when the request is planned, so later edits do not change it.</summary>
public sealed record PurchaseRequestBill(
    string ServiceName,
    string PlanName,
    BillingCycle Cycle,
    decimal Amount,
    string CurrencyCode,
    string CategoryName,
    string SupplierName,
    string? SupplierAddress,
    VatStatus VatStatus);
