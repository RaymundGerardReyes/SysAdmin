using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Billing.PurchaseRequests;
using EduQuest.Domain.Billing.Subscriptions;

namespace EduQuest.Integration.Tests.Billing;

internal static class BillingTestData
{
    public static readonly DateOnly Due = new(2027, 3, 15);
    public static readonly DateTimeOffset Now = new(2027, 3, 1, 0, 0, 0, TimeSpan.Zero);

    public static BillSnapshot Bill(
        DateOnly due, decimal amount = 300m, string currency = "PHP", int number = 1, bool isPaid = false,
        int? reminderDays = null, BillingCycle cycle = BillingCycle.Monthly)
    {
        var subscription = Subscription.Create(
            SubscriptionBusinessId.Create($"SUB-{number:D5}"), Guid.NewGuid(), "Premier", cycle, amount, currency);
        subscription.UpdateVerifiedNextDue(due, BillingVerificationStatus.Verified, "tester", null, Now);
        var profile = PurchaseRequestProfile.Create(subscription.Id);
        profile.UpdateTiming(reminderDays, null, false);
        return new BillSnapshot(subscription, "Zoho Bigin", profile, isPaid, null, null);
    }

    public static PurchaseRequestBill Copy(decimal amount = 11269.44m, string service = "Zoho Bigin", string supplier = "Zoho") =>
        new(service, "Premier", BillingCycle.Monthly, amount, "PHP", "SP-001", supplier, "Chennai", VatStatus.NonVat);

    public static PurchaseRequest Request(PurchaseRequestBill? bill = null) =>
        PurchaseRequest.Plan("PRQ-00001", Guid.NewGuid(), "SUB-00001", Due, bill ?? Copy());
}

internal sealed class ManualTimeProvider(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;
    public override DateTimeOffset GetUtcNow() => Now;
}
