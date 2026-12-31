using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Features.Billing.PaymentsDue;
using EduQuest.Application.Features.Billing.PurchaseRequests;
using EduQuest.Domain.Billing.PurchaseRequests;
using EduQuest.Domain.Common;
using Xunit;
using static EduQuest.Integration.Tests.Billing.BillingTestData;

namespace EduQuest.Integration.Tests.Billing;

public sealed class PaymentTimingUnitTests
{
    [Fact]
    public void U01_OwnReminderDays_WinOverTheRule() => Assert.Equal(3, PaymentTimingPolicy.ReminderDays(3, 14));

    [Fact]
    public void U02_BlankReminder_UsesTheRule() => Assert.Equal(14, PaymentTimingPolicy.ReminderDays(null, 14));

    [Fact]
    public void U03_NoRuleAndNoOwnValue_GivesSeven() => Assert.Equal(7, PaymentTimingPolicy.ReminderDays(null, null));

    [Fact]
    public void U04_ZeroDays_MeansOnlyFromTheDueDate()
    {
        Assert.Equal(0, PaymentTimingPolicy.ReminderDays(0, 14));
        Assert.False(PaymentTimingPolicy.HasStarted(Due.AddDays(-1), Due, 0));
        Assert.True(PaymentTimingPolicy.HasStarted(Due, Due, 0));
    }

    [Fact]
    public void U05_NinetyIsAccepted_NinetyOneAndMinusOneAreRefused()
    {
        var profile = PurchaseRequestProfile.Create(Guid.NewGuid());
        Assert.True(profile.UpdateTiming(90, 90, false));
        foreach (var days in new[] { 91, -1 })
        {
            Assert.Throws<DomainException>(() => profile.UpdateTiming(days, null, false));
            Assert.Throws<DomainException>(() => profile.UpdateTiming(null, days, false));
        }

        Assert.Equal(90, profile.ReminderDays);
    }

    [Fact]
    public void U06_BlankRequestTiming_FollowsTheReminder() => Assert.Equal(20, PaymentTimingPolicy.RequestDays(null, 20));

    [Fact]
    public void U07_RequestTiming_CanBeEarlierThanTheReminder()
    {
        var days = PaymentTimingPolicy.RequestDays(30, 5);
        Assert.True(PaymentTimingPolicy.StartsOn(Due, days) < PaymentTimingPolicy.StartsOn(Due, 5));
    }

    [Fact]
    public void U08_MidnightInManila_ChangesTheDay()
    {
        var clock = new ManualTimeProvider(new DateTimeOffset(2027, 3, 1, 15, 59, 0, TimeSpan.Zero));
        Assert.Equal(new DateOnly(2027, 3, 1), PurchaseRequestReadiness.TodayInManila(clock));
        clock.Now = clock.Now.AddMinutes(1);
        Assert.Equal(new DateOnly(2027, 3, 2), PurchaseRequestReadiness.TodayInManila(clock));
    }

    [Fact]
    public void U09_ReminderDate_CrossesIntoThePreviousYear() =>
        Assert.Equal(new DateOnly(2026, 12, 29), PaymentTimingPolicy.StartsOn(new DateOnly(2027, 1, 5), 7));

    [Fact]
    public void U10_ReminderDate_IsRightAroundLeapDay()
    {
        Assert.Equal(new DateOnly(2028, 2, 29), PaymentTimingPolicy.StartsOn(new DateOnly(2028, 3, 1), 1));
        Assert.Equal(new DateOnly(2027, 2, 28), PaymentTimingPolicy.StartsOn(new DateOnly(2027, 3, 1), 1));
    }

    [Fact]
    public void U11_BillOneDayOutsideTheWindow_IsNotListed()
    {
        var source = Source(Bill(Due, reminderDays: 5));
        Assert.Empty(PaymentsDueBuilder.Build(source, Due.AddDays(-6)).Items);
        Assert.Single(PaymentsDueBuilder.Build(source, Due.AddDays(-5)).Items);
    }

    [Fact]
    public void U12_LateBill_ReportsTheExactDaysLate() =>
        Assert.Equal(-3, PaymentsDueBuilder.Build(Source(Bill(Due)), Due.AddDays(3)).Items.Single().DaysUntilDue);

    [Fact]
    public void U16_Order_IsLateThenTodayThenLater_AndTiesByAmount()
    {
        var items = PaymentsDueBuilder.Build(
            Source(
                Bill(Due.AddDays(4), number: 1),
                Bill(Due, amount: 100m, number: 2),
                Bill(Due.AddDays(-2), number: 3),
                Bill(Due, amount: 900m, number: 4)),
            Due).Items;
        Assert.Equal(["SUB-00003", "SUB-00004", "SUB-00002", "SUB-00001"], items.Select(i => i.BusinessId));
    }

    [Fact]
    public void U17_Totals_StaySeparatePerCurrency()
    {
        var totals = PaymentsDueBuilder.Build(
            Source(Bill(Due, 100m), Bill(Due, 25.5m, "USD", 2), Bill(Due, 50.25m, number: 3)), Due).Totals;
        Assert.Equal([new("PHP", 150.25m), new("USD", 25.5m)], totals);
    }

    [Fact]
    public void U18_PaidBills_AreLeftOutOfTheTotal_ButStillAskForTheNextDate()
    {
        var result = PaymentsDueBuilder.Build(Source(Bill(Due, 100m), Bill(Due, 700m, number: 2, isPaid: true)), Due);
        Assert.Equal(100m, Assert.Single(result.Totals).Amount);
        Assert.Equal("SetNextDueDate", result.Items[^1].NextAction);
    }

    private static PaymentsDueSource Source(params BillSnapshot[] bills) => new(bills, null);
}
