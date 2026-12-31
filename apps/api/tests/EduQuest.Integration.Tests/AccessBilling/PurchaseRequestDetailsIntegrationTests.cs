using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using EduQuest.Integration.Tests.Fixtures;
using Xunit;

namespace EduQuest.Integration.Tests.AccessBilling;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class PurchaseRequestDetailsIntegrationTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task Details_AreSavedOnce_GuardedByVersion_AndThePreviewNeverRecordsAPayment()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        await using var factory = await AccessAndBillingTestHelpers.CreateFactoryWithAdminAsync(fixture, suffix);
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Cf-Access-Jwt-Assertion", "pr-admin-jwt");

        var service = await ExpectAsync(client, HttpMethod.Post, "/api/v1/access/services",
            new { name = $"Bigin {suffix}", category = "CRM", providerVendor = "Zoho" });
        var subscription = await ExpectAsync(client, HttpMethod.Post, "/api/v1/billing/subscriptions",
            new { serviceId = service.GetProperty("id").GetString(), planName = "Premier", cycle = 1, expectedAmount = 11269.44m, currencyCode = "PHP" });
        var baseUrl = $"/api/v1/billing/subscriptions/{subscription.GetProperty("id").GetString()}";
        var url = $"{baseUrl}/purchase-request";

        var before = await client.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal(0, before.GetProperty("rowVersion").GetInt64());
        Assert.Equal("Zoho", before.GetProperty("suggestedSupplierName").GetString());
        Assert.False(before.GetProperty("canPreview").GetBoolean());
        Assert.Equal(3, before.GetProperty("missingItems").GetArrayLength());
        using (var notReady = await client.GetAsync($"{url}/renewal-summary"))
            Assert.Equal(HttpStatusCode.UnprocessableEntity, notReady.StatusCode);

        var due = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(10);
        await ExpectAsync(client, HttpMethod.Post, $"{baseUrl}/verify-due", new
        {
            verifiedNextDueDate = due, verificationStatus = 1, expectedRowVersion = subscription.GetProperty("rowVersion").GetInt64()
        });
        object Details(string supplier, long version) =>
            new { categoryName = "SP-001 - Systems and Platform", supplierName = supplier, vatStatus = 2, expectedRowVersion = version };

        var saved = await ExpectAsync(client, HttpMethod.Put, url, Details("  Zoho  ", 0));
        Assert.Equal("Zoho", saved.GetProperty("supplierName").GetString());
        Assert.Equal(0, saved.GetProperty("missingItems").GetArrayLength());
        using (var stale = await SendAsync(client, HttpMethod.Put, url, Details("Other", 0)))
            Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);

        var updated = await ExpectAsync(client, HttpMethod.Put, url, Details("Zoho Corp", saved.GetProperty("rowVersion").GetInt64()));
        var reloaded = await client.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal(updated.GetProperty("rowVersion").GetInt64(), reloaded.GetProperty("rowVersion").GetInt64());
        Assert.Equal("Zoho Corp", reloaded.GetProperty("supplierName").GetString());

        using var pdf = await client.GetAsync($"{url}/renewal-summary");
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType!.MediaType);
        Assert.Contains($"{due:yyyy-MM}-renewal-summary.pdf", pdf.Content.Headers.ContentDisposition!.ToString(), StringComparison.Ordinal);
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(await pdf.Content.ReadAsByteArrayAsync(), 0, 5));

        var payments = await client.GetFromJsonAsync<JsonElement>(
            $"/api/v1/billing/payments?subscriptionId={subscription.GetProperty("id").GetString()}");
        Assert.Equal(0, payments.GetProperty("items").GetArrayLength());
    }

    private static async Task<JsonElement> ExpectAsync(HttpClient client, HttpMethod method, string url, object payload)
    {
        using var response = await SendAsync(client, method, url, payload);
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{method} {url} returned {(int)response.StatusCode}: {body}");
        return JsonDocument.Parse(body).RootElement.Clone();
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string url, object payload)
    {
        using var request = new HttpRequestMessage(method, url) { Content = JsonContent.Create(payload) };
        request.Headers.Add("Idempotency-Key", $"pr-{Guid.CreateVersion7():N}");
        return await client.SendAsync(request);
    }
}
