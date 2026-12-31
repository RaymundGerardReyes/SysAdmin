using System.Net;
using System.Text.Json;
using EduQuest.Integration.Tests.Billing;
using EduQuest.Integration.Tests.Fixtures;
using Xunit;

namespace EduQuest.Integration.Tests.AccessBilling;

/// <summary>API cases A19 to A30: what EduQuest's own addresses accept and answer.</summary>
[Collection(PostgresIntegrationCollection.Name)]
public sealed class PaymentsDueApiIntegrationTests(PostgresTestFixture fixture)
{
    private const string DueUrl = "/api/v1/billing/payments-due";
    private static string DetailsUrl(Guid id) => $"/api/v1/billing/subscriptions/{id}/purchase-request";

    [Fact]
    public async Task A19_PaymentsDue_HasEveryFieldOverviewNeeds()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var id = await world.AddBillAsync(dueInDays: 5);
        var answer = await world.GetAsync(DueUrl);
        var row = (await world.DueRowAsync(id))!.Value;

        Assert.Equal("2027-03-01", answer.GetProperty("asOfDate").GetString());
        Assert.Equal((11269.44m, "PHP"), (answer.GetProperty("totals")[0].GetProperty("amount").GetDecimal(),
            answer.GetProperty("totals")[0].GetProperty("currencyCode").GetString()));
        Assert.StartsWith("SUB-", row.GetProperty("businessId").GetString(), StringComparison.Ordinal);
        Assert.StartsWith("Service ", row.GetProperty("serviceName").GetString(), StringComparison.Ordinal);
        Assert.Equal("Premier", row.GetProperty("planName").GetString());
        Assert.Equal(11269.44m, row.GetProperty("amount").GetDecimal());
        Assert.Equal("2027-03-06", row.GetProperty("dueDate").GetString());
        Assert.Equal(5, row.GetProperty("daysUntilDue").GetInt32());
        Assert.False(row.GetProperty("isPaid").GetBoolean());
        Assert.Equal("RecordPayment", row.GetProperty("nextAction").GetString());
        Assert.Equal(JsonValueKind.Null, row.GetProperty("requestStatus").ValueKind);
        Assert.Equal(JsonValueKind.Null, row.GetProperty("requestReason").ValueKind);
    }

    [Fact]
    public async Task A20_PaymentsDue_WithoutSignIn_IsRefused()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        using var response = await world.Anonymous().GetAsync(DueUrl);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A21_PaymentsDue_NeedsItsOwnPermission()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        using var without = await (await world.SignInAsync("Billing.GetSubscriptionDueSummary")).GetAsync(DueUrl);
        using var with = await (await world.SignInAsync("Billing.ListPaymentsDue")).GetAsync(DueUrl);
        Assert.Equal((HttpStatusCode.Forbidden, HttpStatusCode.OK), (without.StatusCode, with.StatusCode));
    }

    [Fact]
    public async Task A22_NinetyOneDays_GivesAFieldError_AndSavesNothing()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var id = await world.AddBillAsync(reminder: 10);
        using var response = await BillingWorld.SendAsync(world.Admin, HttpMethod.Put, DetailsUrl(id), BillingWorld.Details(1, reminder: 91));
        Assert.InRange((int)response.StatusCode, 400, 422);
        Assert.Contains("ReminderDays", await response.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(10, (await world.GetAsync(DetailsUrl(id))).GetProperty("reminderDays").GetInt32());
    }

    [Fact]
    public async Task A23_SavingWithoutAnIdempotencyKey_IsRefused()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var id = await world.AddBillAsync(reminder: 10);
        using var response = await BillingWorld.SendAsync(
            world.Admin, HttpMethod.Put, DetailsUrl(id), BillingWorld.Details(1, reminder: 20), idempotencyKey: null);
        Assert.InRange((int)response.StatusCode, 400, 422);
        Assert.Equal(10, (await world.GetAsync(DetailsUrl(id))).GetProperty("reminderDays").GetInt32());
    }

    [Fact]
    public async Task A24_SameIdempotencyKeyTwice_SavesOnce()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var id = await world.AddBillAsync(reminder: 10);
        var key = $"same-{Guid.NewGuid():N}";
        for (var i = 0; i < 2; i++)
        {
            using var response = await BillingWorld.SendAsync(
                world.Admin, HttpMethod.Put, DetailsUrl(id), BillingWorld.Details(1, reminder: 20), key);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        Assert.Equal(2, (await world.GetAsync(DetailsUrl(id))).GetProperty("rowVersion").GetInt64());
    }

    [Fact]
    public async Task A25_OldVersion_GivesConflict()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var id = await world.AddBillAsync();
        await world.SaveDetailsAsync(id, reminder: 20);
        using var response = await BillingWorld.SendAsync(world.Admin, HttpMethod.Put, DetailsUrl(id), BillingWorld.Details(1, reminder: 30));
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task A26_UnknownSubscription_GivesNotFound()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var url = DetailsUrl(Guid.NewGuid());
        using var details = await world.Admin.GetAsync(url);
        using var history = await world.Admin.GetAsync($"{url}s");
        Assert.Equal((HttpStatusCode.NotFound, HttpStatusCode.NotFound), (details.StatusCode, history.StatusCode));
    }

    [Fact]
    public async Task A27_History_IsNewestFirst()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var id = await world.AddBillAsync(dueInDays: 5);
        await world.Worker.RunSweepAsync();
        await world.SetDueDateAsync(id, new DateOnly(2027, 4, 6));
        world.Clock.Now = world.Clock.Now.AddDays(35);
        await world.Worker.RunSweepAsync();
        Assert.Equal(["2027-04-06", "2027-03-06"], (await world.RequestsAsync(id)).Select(r => r.GetProperty("dueDate").GetString()));
    }

    [Fact]
    public async Task A28_RetryOnASubmittedRequest_IsRefused()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        var id = await world.AddBillAsync();
        await world.Worker.RunSweepAsync();
        using var response = await world.RetryAsync(world.Admin, (await world.RequestsAsync(id)).Single());
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("PURCHASE_REQUEST_NOT_RETRYABLE", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Equal("Submitted", await world.StatusAsync(id));
    }

    [Fact]
    public async Task A29_RetryWithoutPermission_IsForbidden()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        world.Zoho.Before = call => call == "create" ? InMemoryZoho.Answer(HttpStatusCode.BadRequest) : null;
        var id = await world.AddBillAsync();
        await world.Worker.RunSweepAsync();
        var reader = await world.SignInAsync("Billing.ListPurchaseRequests");
        using var response = await world.RetryAsync(reader, (await world.RequestsAsync(id)).Single());
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("Failed", await world.StatusAsync(id));
    }

    [Fact]
    public async Task A30_Errors_IncludeACorrelationId_AndNoInternalDetails()
    {
        await using var world = await BillingWorld.CreateAsync(fixture);
        using var response = await world.Admin.GetAsync(DetailsUrl(Guid.NewGuid()));
        var body = await response.Content.ReadAsStringAsync();
        Assert.False(string.IsNullOrWhiteSpace(JsonDocument.Parse(body).RootElement.GetProperty("correlationId").GetString()));
        foreach (var detail in new[] { "Exception", " at EduQuest", "Npgsql", "SELECT " })
            Assert.DoesNotContain(detail, body, StringComparison.Ordinal);
    }
}
