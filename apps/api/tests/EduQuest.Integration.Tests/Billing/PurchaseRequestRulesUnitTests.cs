using EduQuest.Domain.Billing.Payments;
using EduQuest.Domain.Billing.PurchaseRequests;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Common;
using Xunit;
using static EduQuest.Integration.Tests.Billing.BillingTestData;

namespace EduQuest.Integration.Tests.Billing;

public sealed class PurchaseRequestRulesUnitTests
{
    private static readonly TimeSpan Lease = TimeSpan.FromMinutes(5);

    [Fact]
    public void U13_PaymentCoveringTheDueDate_MarksItPaid() =>
        Assert.True(PaymentCoverage.IsPaid(Due, [Paid(Due, Due.AddMonths(1))]));

    [Fact]
    public void U14_VoidedPayment_DoesNotMarkItPaid()
    {
        var payment = Paid(Due, Due.AddMonths(1));
        var reversal = payment with { PaymentId = Guid.NewGuid(), EntryStatus = PaymentStatus.VoidEntry, VoidedPaymentId = payment.PaymentId };
        Assert.False(PaymentCoverage.IsPaid(Due, [payment, reversal]));
    }

    [Fact]
    public void U15_PaymentForAnOlderPeriod_DoesNotMarkItPaid()
    {
        Assert.False(PaymentCoverage.IsPaid(Due, [Paid(Due.AddMonths(-1), Due.AddDays(-1))]));
        Assert.False(PaymentCoverage.IsPaid(Due, [Paid(Due.AddMonths(-1), Due)]));
    }

    [Fact]
    public void U19_NewRequest_StartsPlanned_WithACopyOfTheBill()
    {
        var request = Request(Copy(11269.444m));
        Assert.Equal(PurchaseRequestStatus.Planned, request.Status);
        Assert.Equal((11269.44m, "Zoho Bigin", "SP-001", "Zoho", VatStatus.NonVat),
            (request.Amount, request.ServiceName, request.CategoryName, request.SupplierName, request.VatStatus));
        Assert.Equal("EQ-SUB-00001-2027-03", request.Reference);
        Assert.Null(request.ZohoRequestId);
    }

    [Fact]
    public void U20_SubmittedRequest_CannotGoBackToSending()
    {
        var request = Created();
        request.MarkSubmitted();
        Assert.False(request.CanBeClaimed(Now.AddYears(1)));
        Assert.Throws<DomainException>(() => request.Claim(Now.AddYears(1), Lease));
    }

    [Fact]
    public void U21_Retry_IsAllowedOnlyFromFailedOrHeld()
    {
        var failed = Claimed();
        failed.Fail("No");
        var held = Request();
        held.Hold("Check");
        var submitted = Created();
        submitted.MarkSubmitted();

        foreach (var request in new[] { failed, held })
        {
            request.Retry(Copy());
            Assert.Equal(PurchaseRequestStatus.Planned, request.Status);
        }

        foreach (var request in new[] { Request(), Claimed(), Created(), submitted })
            Assert.Throws<DomainException>(() => request.Retry(Copy()));
    }

    [Fact]
    public void U22_Cancel_IsAllowedBeforeSending_AndRefusedAfter()
    {
        var planned = Request();
        planned.Cancel("Stopped");
        Assert.Equal(PurchaseRequestStatus.Cancelled, planned.Status);
        Assert.Throws<DomainException>(() => Claimed().Cancel("Stopped"));
        Assert.Throws<DomainException>(() => Created().Cancel("Stopped"));
    }

    [Fact]
    public void U23_DueDateMovedWithinThePeriod_KeepsTheKey()
    {
        Assert.Equal(
            RenewalSchedule.PeriodKeyFor(new DateOnly(2027, 3, 5), BillingCycle.Monthly),
            RenewalSchedule.PeriodKeyFor(new DateOnly(2027, 3, 28), BillingCycle.Monthly));
        Assert.NotEqual(
            RenewalSchedule.PeriodKeyFor(new DateOnly(2027, 3, 28), BillingCycle.Monthly),
            RenewalSchedule.PeriodKeyFor(new DateOnly(2027, 4, 5), BillingCycle.Monthly));
        Assert.Equal(
            RenewalSchedule.PeriodKeyFor(new DateOnly(2027, 3, 28), BillingCycle.OneTime),
            RenewalSchedule.PeriodKeyFor(new DateOnly(2027, 9, 5), BillingCycle.OneTime));
    }

    [Fact]
    public void U24_DueDateCloserThanHalfACycle_IsTreatedAsSuspicious()
    {
        var last = new DateOnly(2027, 3, 31);
        Assert.True(RenewalSchedule.IsTooCloseToPrevious(new DateOnly(2027, 4, 2), last, BillingCycle.Monthly));
        Assert.False(RenewalSchedule.IsTooCloseToPrevious(new DateOnly(2027, 4, 30), last, BillingCycle.Monthly));
        Assert.True(RenewalSchedule.IsTooCloseToPrevious(new DateOnly(2027, 8, 1), last, BillingCycle.Annual));
        Assert.False(RenewalSchedule.IsTooCloseToPrevious(new DateOnly(2027, 4, 2), null, BillingCycle.Monthly));
    }

    private static LedgerCoverage Paid(DateOnly from, DateOnly to) =>
        new(Guid.NewGuid(), from, to, PaymentStatus.Recorded, null);

    private static PurchaseRequest Claimed()
    {
        var request = Request();
        request.Claim(Now, Lease);
        return request;
    }

    private static PurchaseRequest Created()
    {
        var request = Claimed();
        request.MarkCreated("9001", "PR-1");
        return request;
    }
}
