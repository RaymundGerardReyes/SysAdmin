using EduQuest.Application.Abstractions.Billing;
using EduQuest.Domain.Billing.PurchaseRequests;
using EduQuest.Domain.Billing.Subscriptions;

namespace EduQuest.Infrastructure.ZohoExpense;

public static class ZohoPurchaseRequestContent
{
    public static ZohoNewPurchaseRequest Build(
        PurchaseRequest request, string categoryId, string currencyId, IRenewalSummaryRenderer renderer, DateOnly today)
    {
        var period = RenewalSchedule.ExpectedPeriod(request.DueDate, request.Cycle);
        var vat = request.VatStatus switch
        {
            VatStatus.Vat => "VAT",
            VatStatus.NonVat => "Non-VAT",
            _ => "Not set"
        };
        var pdf = renderer.Render(new RenewalSummaryDocument(
            request.Reference, today, request.ServiceName, request.PlanName,
            request.Cycle == BillingCycle.OneTime ? "One time" : request.Cycle.ToString(),
            request.Amount, request.CurrencyCode, request.DueDate, period?.StartDate, period?.EndDate,
            request.CategoryName, request.SupplierName, request.SupplierAddress, vat));

        return new ZohoNewPurchaseRequest(
            request.Reference,
            request.DueDate,
            $"{request.ServiceName}, {request.PlanName}",
            request.Amount,
            categoryId,
            currencyId,
            $"Renewal of {request.ServiceName}, due {request.DueDate:yyyy-MM-dd}.",
            $"Supplier: {request.SupplierName}\nAddress: {request.SupplierAddress ?? "Not set"}\nVAT: {vat}\nPrepared by EduQuest ({request.BusinessId}).",
            $"{request.Reference}-renewal-summary.pdf",
            pdf);
    }
}
