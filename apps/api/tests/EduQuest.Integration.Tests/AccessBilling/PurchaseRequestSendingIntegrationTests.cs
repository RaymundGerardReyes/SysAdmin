using EduQuest.Domain.Billing.PurchaseRequests;
using EduQuest.Infrastructure.Persistence.Context;
using EduQuest.Integration.Tests.Billing;
using EduQuest.Integration.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace EduQuest.Integration.Tests.AccessBilling;

/// <summary>Integration cases where everything goes to plan, or must not start at all.</summary>
[Collection(PostgresIntegrationCollection.Name)]
public sealed class PurchaseRequestSendingIntegrationTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task I10_FullRun_EndsSubmittedWithAZohoNumber()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var id = await world.AddBillAsync();
        await world.Worker.RunSweepAsync();
        var request = (await world.RequestsAsync(id)).Single();
        var record = Assert.Single(world.Zoho.Records);
        Assert.Equal(("Submitted", "PR-9001"), (request.GetProperty("status").GetString(), request.GetProperty("zohoRequestNumber").GetString()));
        Assert.Matches("^PRQ-[0-9]{5,}$", request.GetProperty("businessId").GetString());
        Assert.Equal(("submitted", 11269.44m, "cat-1"), (record.Status, record.Price, record.CategoryId));
        Assert.Equal(request.GetProperty("reference").GetString(), record.Reference);
    }

    [Fact]
    public async Task I11_SecondSweep_SendsNothingNew()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var id = await world.AddBillAsync();
        await world.Worker.RunSweepAsync();
        var calls = world.Zoho.Calls.Count;
        world.Clock.Now = world.Clock.Now.AddDays(1);
        await world.Worker.RunSweepAsync();
        Assert.Equal(calls, world.Zoho.Calls.Count);
        Assert.Single(await world.RequestsAsync(id));
    }

    [Fact]
    public async Task I12_TwoWorkersAtTheSameMoment_MakeOneRequest()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        world.Zoho.Delay = TimeSpan.FromMilliseconds(100);
        var id = await world.AddBillAsync();
        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(() => world.Worker.RunSweepAsync())));
        await world.Worker.RunSweepAsync();
        Assert.Equal((1, 1), (world.Zoho.CountOf("create"), world.Zoho.CountOf("submit")));
        Assert.Equal("Submitted", (await world.RequestsAsync(id)).Single().GetProperty("status").GetString());
    }

    [Fact]
    public async Task I13_Database_RefusesASecondRequestForTheSamePeriod()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var id = await world.AddBillAsync();
        await using var scope = world.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
        foreach (var day in new[] { 6, 20 })
        {
            db.PurchaseRequests.Add(PurchaseRequest.Plan(
                $"PRQ-T{Guid.NewGuid():N}"[..20], id, "SUB-T", new DateOnly(2027, 3, day), BillingTestData.Copy()));
        }

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal("ux_purchase_requests_subscription_period", Assert.IsType<PostgresException>(error.InnerException).ConstraintName);
    }

    [Fact]
    public async Task I14_AutomaticOff_PlansNothing()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var id = await world.AddBillAsync(automatic: false);
        await world.Worker.RunSweepAsync();
        Assert.Empty(await world.RequestsAsync(id));
    }

    [Fact]
    public async Task I15_MissingSupplierOrCategory_PlansNothing_AndOverviewAsksForIt()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var ids = new[] { await world.AddBillAsync(supplier: null), await world.AddBillAsync(category: null) };
        await world.Worker.RunSweepAsync();
        foreach (var id in ids)
        {
            Assert.Empty(await world.RequestsAsync(id));
            Assert.Equal("CompleteDetails", (await world.DueRowAsync(id))!.Value.GetProperty("nextAction").GetString());
        }
    }

    [Fact]
    public async Task I16_FeatureDisabled_MeansNoActivity()
    {
        await using var world = await BillingWorld.CreateAsync(fixture, enabled: false);
        var id = await world.AddBillAsync();
        Assert.Equal(0, await world.Worker.RunSweepAsync());
        Assert.Empty(await world.RequestsAsync(id));
        Assert.Empty(world.Zoho.Calls);
        Assert.False((await world.GetAsync($"/api/v1/billing/subscriptions/{id}/purchase-request")).GetProperty("isSendingEnabled").GetBoolean());
    }

    [Fact]
    public async Task I27_NextMonthsBill_GetsANewRequestAndNumber()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var id = await world.AddBillAsync();
        await world.Worker.RunSweepAsync();
        await world.SetDueDateAsync(id, new DateOnly(2027, 4, 6));
        world.Clock.Now = world.Clock.Now.AddDays(31);
        await world.Worker.RunSweepAsync();
        var requests = await world.RequestsAsync(id);
        Assert.Equal(2, requests.Select(r => r.GetProperty("businessId").GetString()).Distinct().Count());
        Assert.Equal(2, world.Zoho.Records.Select(r => r.Reference).Distinct().Count());
        Assert.All(requests, r => Assert.Equal("Submitted", r.GetProperty("status").GetString()));
    }

    [Fact]
    public async Task I29_EveryChange_IsInTheAuditTrail_WithoutTheToken()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var id = await world.AddBillAsync();
        await world.Worker.RunSweepAsync();
        var requestId = (await world.RequestsAsync(id)).Single().GetProperty("id").GetGuid();
        var events = await world.ScalarAsync<string>($"""
            SELECT string_agg(command_name || ':' || actor_id, ',' ORDER BY id) FROM governance.audit_events
            WHERE target_entity_type = 'PurchaseRequest' AND target_entity_id = '{requestId}'
            """);
        Assert.Equal(
            ["Billing.PlanPurchaseRequest", "Billing.StartPurchaseRequest", "Billing.UpdatePurchaseRequest", "Billing.UpdatePurchaseRequest"],
            events.Split(',').Select(e => e.Replace(":system:purchase-requests", string.Empty, StringComparison.Ordinal)));
        Assert.Equal(0L, await world.ScalarAsync<long>("""
            SELECT (SELECT count(*) FROM governance.audit_changes WHERE coalesce(old_value_json::text, '') || coalesce(new_value_json::text, '') LIKE '%local-test-token%')
                 + (SELECT count(*) FROM governance.record_versions WHERE snapshot_json::text LIKE '%local-test-token%')
            """));
    }

    [Fact]
    public async Task I30_WholeFlow_WorksWithTheLimitedRole_AndNeverTouchesPayments()
    {
        await using var world = await BillingWorld.CreateAsync(fixture, role: "eduquest_app");
        var before = await world.ScalarAsync<long>("SELECT count(*) FROM billing.payments");
        var id = await world.AddBillAsync();
        await world.Worker.RunSweepAsync();
        Assert.Equal("Submitted", await world.StatusAsync(id));
        Assert.Equal(before, await world.ScalarAsync<long>("SELECT count(*) FROM billing.payments"));
        Assert.False((await world.DueRowAsync(id))!.Value.GetProperty("isPaid").GetBoolean());
    }
}
