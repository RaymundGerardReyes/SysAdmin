using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Billing.PurchaseRequests;

namespace EduQuest.Application.Features.Billing.PurchaseRequests;

/// <param name="RowVersion">0 until details are saved for the first time.</param>
/// <param name="IsSendingEnabled">False until Zoho is connected; nothing is sent.</param>
/// <param name="CanPreview">True when there is a verified due date and an amount to print.</param>
public sealed record PurchaseRequestDetailsDto(
    Guid SubscriptionId,
    string? CategoryName,
    string? SupplierName,
    string? SupplierAddress,
    string VatStatus,
    int? ReminderDays,
    int? RequestDays,
    bool CreateAutomatically,
    bool IsSendingEnabled,
    string? SuggestedSupplierName,
    IReadOnlyList<string> MissingItems,
    bool CanPreview,
    long RowVersion)
{
    public static PurchaseRequestDetailsDto From(
        SubscriptionDueSummaryDto subscription,
        PurchaseRequestProfile? profile,
        string? suggestedSupplierName,
        DateOnly today,
        bool isSendingEnabled,
        long rowVersion) =>
        new(
            subscription.Id,
            profile?.CategoryName,
            profile?.SupplierName,
            profile?.SupplierAddress,
            (profile?.VatStatus ?? Domain.Billing.PurchaseRequests.VatStatus.NotSet).ToString(),
            profile?.ReminderDays,
            profile?.RequestDays,
            profile?.CreateAutomatically ?? false,
            isSendingEnabled,
            suggestedSupplierName,
            PurchaseRequestReadiness.FindMissing(subscription, profile, today),
            PurchaseRequestReadiness.HasVerifiedDueDate(subscription) && subscription.ExpectedAmount > 0m,
            rowVersion);
}
