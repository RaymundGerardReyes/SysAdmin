namespace EduQuest.Application.Abstractions.Billing;

/// <summary>Everything printed on the renewal summary. It describes an expected charge, never a payment.</summary>
public sealed record RenewalSummaryDocument(
    string Reference,
    DateOnly PreparedOn,
    string ServiceName,
    string PlanName,
    string BillingCycle,
    decimal Amount,
    string CurrencyCode,
    DateOnly DueDate,
    DateOnly? PeriodStart,
    DateOnly? PeriodEnd,
    string? CategoryName,
    string? SupplierName,
    string? SupplierAddress,
    string VatLabel);

public interface IRenewalSummaryRenderer
{
    byte[] Render(RenewalSummaryDocument document);
}
