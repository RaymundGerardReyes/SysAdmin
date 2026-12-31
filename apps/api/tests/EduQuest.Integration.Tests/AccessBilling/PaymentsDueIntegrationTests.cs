using EduQuest.Infrastructure.BackgroundWorkers;
using EduQuest.Integration.Tests.Billing;
using EduQuest.Integration.Tests.Fixtures;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EduQuest.Integration.Tests.AccessBilling;

/// <summary>Integration cases I01 to I09: timing, reminders and paid bills.</summary>
[Collection(PostgresIntegrationCollection.Name)]
public sealed class PaymentsDueIntegrationTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task I01_EachSubscription_AppearsOnItsOwnDay()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var early = await world.AddBillAsync(dueInDays: 40, reminder: 30);
        var late = await world.AddBillAsync(dueInDays: 40, reminder: 3);
        foreach (var (days, showsEarly, showsLate) in new[] { (9, false, false), (10, true, false), (36, true, false), (37, true, true) })
        {
            world.Clock.Now = new DateTimeOffset(2027, 3, 1, 4, 0, 0, TimeSpan.Zero).AddDays(days);
            Assert.Equal((showsEarly, showsLate), (await Shows(world, early), await Shows(world, late)));
        }
    }

    [Fact]
    public async Task I02_ChangingTheRule_ChangesSubscriptionsLeftBlank()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var id = await world.AddBillAsync(dueInDays: 15);
        await world.SetRuleAsync(10);
        Assert.False(await Shows(world, id));
        await world.SetRuleAsync(15, version: 1);
        Assert.True(await Shows(world, id));
    }

    [Fact]
    public async Task I03_ChangingTheRule_DoesNotChangeOneWithItsOwnValue()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var id = await world.AddBillAsync(dueInDays: 15, reminder: 5);
        await world.SetRuleAsync(60);
        Assert.False(await Shows(world, id));
    }

    [Fact]
    public async Task I04_RuleSwitchedOff_StopsAlerts_ButOverviewKeepsTheBill()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var id = await world.AddBillAsync(dueInDays: 15);
        await world.SetRuleAsync(20, enabled: false);
        await AlertSweepAsync(world);
        Assert.Equal(0, await AlertsAsync(world, id));
        Assert.True(await Shows(world, id));
    }

    [Fact]
    public async Task I05_ReminderAlert_IsCreatedOncePerDay_UsingTheOwnValue()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var id = await world.AddBillAsync(dueInDays: 20, reminder: 20);
        await AlertSweepAsync(world);
        await AlertSweepAsync(world);
        Assert.Equal(1, await AlertsAsync(world, id));
        world.Clock.Now = world.Clock.Now.AddDays(1);
        await AlertSweepAsync(world);
        Assert.Equal(2, await AlertsAsync(world, id));
    }

    [Fact]
    public async Task I06_RecordingAPayment_MarksTheBillPaid()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var id = await world.AddBillAsync();
        await world.PayAsync(id, world.Today.AddDays(5));
        var row = (await world.DueRowAsync(id))!.Value;
        Assert.Equal((true, "SetNextDueDate"), (row.GetProperty("isPaid").GetBoolean(), row.GetProperty("nextAction").GetString()));
        Assert.Equal(0, (await world.GetAsync("/api/v1/billing/payments-due")).GetProperty("totals").GetArrayLength());
    }

    [Fact]
    public async Task I07_VoidingThatPayment_BringsTheBillBack()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var id = await world.AddBillAsync();
        var payment = await world.PayAsync(id, world.Today.AddDays(5));
        await world.ExpectAsync(HttpMethod.Post, $"/api/v1/billing/payments/{payment}/void",
            new { voidBusinessId = $"PAY-V{Guid.NewGuid():N}"[..14].ToUpperInvariant(), auditReason = "Wrong amount entered" });
        var row = (await world.DueRowAsync(id))!.Value;
        Assert.Equal((false, "RecordPayment"), (row.GetProperty("isPaid").GetBoolean(), row.GetProperty("nextAction").GetString()));
    }

    [Fact]
    public async Task I08_SettingTheNextDueDate_ClearsTheRow()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var id = await world.AddBillAsync();
        await world.PayAsync(id, world.Today.AddDays(5));
        await world.SetDueDateAsync(id, world.Today.AddDays(36));
        Assert.False(await Shows(world, id));
    }

    [Fact]
    public async Task I09_PausedSubscription_Disappears()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var id = await world.AddBillAsync();
        Assert.True(await Shows(world, id));
        await world.ChangeStatusAsync(id, 2);
        Assert.False(await Shows(world, id));
    }

    private static async Task<bool> Shows(BillingWorld world, Guid id) => await world.DueRowAsync(id) is not null;

    private static Task<int> AlertSweepAsync(BillingWorld world) =>
        ActivatorUtilities.CreateInstance<FutureDueNotificationSchedulerWorker>(world.Services).RunScheduledSweepAsync();

    private static async Task<int> AlertsAsync(BillingWorld world, Guid id) =>
        (int)await world.ScalarAsync<long>(
            $"SELECT count(*) FROM notifications.notifications WHERE trigger_type = 4 AND subject_entity_id = '{id}'");
}
