using System.Net;
using System.Net.Http.Headers;
using EduQuest.Integration.Tests.Billing;
using EduQuest.Integration.Tests.Fixtures;
using Xunit;

namespace EduQuest.Integration.Tests.AccessBilling;

/// <summary>Integration cases where something goes wrong. A second request must never appear in Zoho.</summary>
[Collection(PostgresIntegrationCollection.Name)]
public sealed class PurchaseRequestRecoveryIntegrationTests(PostgresTestFixture fixture)
{
    private static readonly TimeSpan PastEveryWait = TimeSpan.FromMinutes(6);

    [Fact]
    public async Task I17_StoppedWhileSending_LooksUpBeforeCreating()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var id = await world.AddBillAsync();
        using var stop = new CancellationTokenSource();
        world.Zoho.AfterSaving = () => { stop.Cancel(); throw new OperationCanceledException(stop.Token); };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => world.Worker.RunSweepAsync(stop.Token));
        Assert.Equal("Sending", await world.StatusAsync(id));

        world.Zoho.AfterSaving = () => { };
        await world.Worker.RunSweepAsync();
        Assert.Equal("Sending", await world.StatusAsync(id));

        world.Clock.Now += PastEveryWait;
        await world.Worker.RunSweepAsync();
        Assert.Equal("Submitted", await world.StatusAsync(id));
        Assert.Equal(1, world.Zoho.CountOf("create"));
    }

    [Fact]
    public async Task I18_RequestAlreadyInZoho_IsUsed()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var id = await world.AddBillAsync();
        var businessId = (await world.GetAsync($"/api/v1/billing/subscriptions/{id}")).GetProperty("businessId").GetString();
        world.Zoho.Add($"EQ-{businessId}-2027-03");
        await world.Worker.RunSweepAsync();
        Assert.Equal(("Submitted", 0), (await world.StatusAsync(id), world.Zoho.CountOf("create")));
    }

    [Fact]
    public async Task I19_TimeoutAndNotFound_IsHeldForAPerson()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        world.Zoho.Before = call => call == "create" ? throw new TaskCanceledException() : null;
        var id = await world.AddBillAsync();
        await world.Worker.RunSweepAsync();
        Assert.Equal("Checking", await world.StatusAsync(id));
        world.Clock.Now += PastEveryWait;
        await world.Worker.RunSweepAsync();
        Assert.Equal(("Held", 1), (await world.StatusAsync(id), world.Zoho.CountOf("create")));
        Assert.Equal("ReviewRequest", (await world.DueRowAsync(id))!.Value.GetProperty("nextAction").GetString());
    }

    [Fact]
    public async Task I20_SubmitFailsAfterCreate_OnlySubmitIsRepeated()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        world.Zoho.Before = call => call == "submit" ? InMemoryZoho.Answer(HttpStatusCode.BadGateway) : null;
        var id = await world.AddBillAsync();
        await world.Worker.RunSweepAsync();
        Assert.Equal("Created", await world.StatusAsync(id));
        world.Zoho.Before = _ => null;
        world.Clock.Now += PastEveryWait;
        await world.Worker.RunSweepAsync();
        Assert.Equal("Submitted", await world.StatusAsync(id));
        Assert.Equal((1, 2), (world.Zoho.CountOf("create"), world.Zoho.CountOf("submit")));
    }

    [Fact]
    public async Task I21_TooManyRequests_WaitsUntilItsTime_ThenSucceeds()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        world.Zoho.Before = call =>
        {
            if (call != "create") return null;
            var busy = InMemoryZoho.Answer(HttpStatusCode.TooManyRequests);
            busy.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromMinutes(20));
            return busy;
        };
        var id = await world.AddBillAsync();
        await world.Worker.RunSweepAsync();
        world.Zoho.Before = _ => null;
        world.Clock.Now += TimeSpan.FromMinutes(19);
        await world.Worker.RunSweepAsync();
        Assert.Equal(("Planned", 1), (await world.StatusAsync(id), world.Zoho.CountOf("create")));
        world.Clock.Now += TimeSpan.FromMinutes(2);
        await world.Worker.RunSweepAsync();
        Assert.Equal("Submitted", await world.StatusAsync(id));
    }

    [Fact]
    public async Task I22_RejectedRequest_IsNotRetriedByItself()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        world.Zoho.Before = call => call == "create"
            ? InMemoryZoho.Answer(HttpStatusCode.BadRequest, new { code = 15, message = "Category is inactive." }) : null;
        var id = await world.AddBillAsync();
        await world.Worker.RunSweepAsync();
        world.Clock.Now += TimeSpan.FromDays(1);
        await world.Worker.RunSweepAsync();
        var request = (await world.RequestsAsync(id)).Single();
        Assert.Equal(("Failed", 1), (request.GetProperty("status").GetString(), world.Zoho.CountOf("create")));
        Assert.Contains("Category is inactive.", request.GetProperty("statusReason").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task I23_RetryAfterFixingDetails_UsesTheNewDetails()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var id = await world.AddBillAsync(category: "Unknown category");
        await world.Worker.RunSweepAsync();
        Assert.Equal(("Failed", 0), (await world.StatusAsync(id), world.Zoho.CountOf("create")));
        await world.SaveDetailsAsync(id, category: "SP-002", supplier: "Zoho Corporation");
        using var retry = await world.RetryAsync(world.Admin, (await world.RequestsAsync(id)).Single());
        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
        await world.Worker.RunSweepAsync();
        var record = Assert.Single(world.Zoho.Records);
        Assert.Equal("cat-2", record.CategoryId);
        Assert.Contains("Supplier: Zoho Corporation", record.Notes, StringComparison.Ordinal);
    }

    [Fact]
    public async Task I24_TwoPeopleRetryTogether_OnlyOneIsAccepted()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        world.Zoho.Before = call => call == "create" ? InMemoryZoho.Answer(HttpStatusCode.BadRequest) : null;
        var id = await world.AddBillAsync();
        await world.Worker.RunSweepAsync();
        world.Zoho.Before = _ => null;
        var request = (await world.RequestsAsync(id)).Single();
        var second = await world.SignInAsync("Billing.RetryPurchaseRequest");
        var answers = await Task.WhenAll(world.RetryAsync(world.Admin, request), world.RetryAsync(second, request));
        Assert.Single(answers, a => a.StatusCode == HttpStatusCode.OK);
        Assert.Single(answers, a => a.StatusCode == HttpStatusCode.Conflict);
        await world.Worker.RunSweepAsync();
        Assert.Single(world.Zoho.Records);
    }

    [Fact]
    public async Task I25_SubscriptionCancelledBeforeSending_CancelsTheRequest()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var id = await PlannedButNotSentAsync(world);
        await world.ChangeStatusAsync(id, 3);
        await world.Worker.RunSweepAsync();
        Assert.Equal("Cancelled", await world.StatusAsync(id));
        Assert.Empty(world.Zoho.Records);
    }

    [Fact]
    public async Task I26_AmountEditedAfterPlanning_LeavesTheCopiedAmount()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var id = await PlannedButNotSentAsync(world);
        await world.EditPlanAsync(id, 99999m);
        await world.Worker.RunSweepAsync();
        Assert.Equal(11269.44m, Assert.Single(world.Zoho.Records).Price);
    }

    [Fact]
    public async Task I28_OneFailingRequest_DoesNotStopTheOthers()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var broken = await world.AddBillAsync(dueInDays: 1);
        var others = new[] { await world.AddBillAsync(dueInDays: 2), await world.AddBillAsync(dueInDays: 3) };
        var first = true;
        world.Zoho.Before = _ =>
        {
            if (!first) return null;
            first = false;
            throw new InvalidOperationException("Unexpected");
        };
        await world.Worker.RunSweepAsync();
        Assert.Equal("Sending", await world.StatusAsync(broken));
        foreach (var id in others) Assert.Equal("Submitted", await world.StatusAsync(id));
    }

    /// <summary>Zoho could not be reached, so nothing was sent and the next try is due.</summary>
    private static async Task<Guid> PlannedButNotSentAsync(BillingWorld world)
    {
        world.Zoho.Before = _ => throw new HttpRequestException(HttpRequestError.ConnectionError);
        var id = await world.AddBillAsync();
        await world.Worker.RunSweepAsync();
        Assert.Equal("Planned", await world.StatusAsync(id));
        world.Zoho.Before = _ => null;
        world.Clock.Now += PastEveryWait;
        return id;
    }
}
