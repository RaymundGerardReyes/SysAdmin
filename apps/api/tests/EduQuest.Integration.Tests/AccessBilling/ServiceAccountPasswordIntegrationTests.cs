using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EduQuest.Domain.Identity.Users;
using EduQuest.Infrastructure.Persistence.Context;
using EduQuest.Integration.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EduQuest.Integration.Tests.AccessBilling;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class ServiceAccountPasswordIntegrationTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task Password_IsEncryptedInDatabase_NeverRecordedElsewhere_AndOnlyTheRecipientCanOpenIt()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var password = $"First-pass-{suffix}!";
        await using var factory = await AccessAndBillingTestHelpers.CreateFactoryWithAdminAsync(fixture, suffix);
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Cf-Access-Jwt-Assertion", "pw-admin-jwt");

        var serviceId = await CreateAsync(client, "/api/v1/access/services", new
        {
            name = $"Canva {suffix}", category = "Design & Creative", providerVendor = "Canva",
            portalUrl = "https://www.canva.com", notes = (string?)null
        });
        var accountId = await CreateAsync(client, "/api/v1/access/service-accounts", new
        {
            serviceId, accountIdentifier = $"design-{suffix}@eduquest.internal", displayLabel = "Design team",
            isSharedAccount = true, password
        });

        // The register says a password exists but never returns it or its internal reference.
        var listJson = await client.GetStringAsync($"/api/v1/access/service-accounts?serviceId={serviceId}");
        using (var list = JsonDocument.Parse(listJson))
        {
            Assert.True(list.RootElement[0].GetProperty("hasStoredPassword").GetBoolean());
            Assert.NotEqual(JsonValueKind.Null, list.RootElement[0].GetProperty("passwordUpdatedAtUtc").ValueKind);
        }
        Assert.DoesNotContain(password, listJson, StringComparison.Ordinal);
        Assert.DoesNotContain("vault://", listJson, StringComparison.Ordinal);

        // Neither the text nor a plain hash of it is in the password, audit, outbox or idempotency tables.
        await AssertNotRecordedAsync(password);

        var employeeId = await SeedEmployeeLinkedToAdminAsync(factory, client, suffix);
        await ExpectAsync(client, HttpMethod.Post, $"/api/v1/access/service-accounts/{accountId}/verify",
            new { verificationStatus = 1, verificationNotes = "Checked", expectedRowVersion = await RowVersionAsync(client, accountId) });
        var assignmentId = await CreateAsync(client, "/api/v1/access/assignments/grant",
            new { serviceAccountId = accountId, employeeId, accessRole = "Editor" }, "assignmentId");

        var releaseId = await CreateAsync(client, $"/api/v1/access/assignments/{assignmentId}/credential-releases", new { }, "releaseId");
        var redeemed = await ExpectAsync(client, HttpMethod.Post, $"/api/v1/access/credential-releases/{releaseId}/redeem", new { });
        Assert.Equal(password, redeemed.GetProperty("secretValue").GetString());

        // Changing the password cancels a link that was sent for the old one.
        var staleReleaseId = await CreateAsync(client, $"/api/v1/access/assignments/{assignmentId}/credential-releases", new { }, "releaseId");
        await ExpectAsync(client, HttpMethod.Put, $"/api/v1/access/service-accounts/{accountId}",
            new { displayLabel = "Design team", newPassword = "Second-pass!", expectedRowVersion = await RowVersionAsync(client, accountId) });
        using (var stale = await SendAsync(client, HttpMethod.Post, $"/api/v1/access/credential-releases/{staleReleaseId}/redeem", new { }))
        {
            Assert.False(stale.IsSuccessStatusCode);
        }

        // Renaming keeps the password; removing it stops new links.
        var renamed = await ExpectAsync(client, HttpMethod.Put, $"/api/v1/access/service-accounts/{accountId}",
            new { displayLabel = "Design", expectedRowVersion = await RowVersionAsync(client, accountId) });
        Assert.True(renamed.GetProperty("hasStoredPassword").GetBoolean());
        var removed = await ExpectAsync(client, HttpMethod.Put, $"/api/v1/access/service-accounts/{accountId}",
            new { displayLabel = "Design", removePassword = true, expectedRowVersion = await RowVersionAsync(client, accountId) });
        Assert.False(removed.GetProperty("hasStoredPassword").GetBoolean());
        using var refused = await SendAsync(client, HttpMethod.Post, $"/api/v1/access/assignments/{assignmentId}/credential-releases", new { });
        Assert.Contains("SERVICE_ACCOUNT_NO_VAULT_REFERENCE", await refused.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task OlderEnvironmentReference_CannotBeUsedToReleaseAServerSecret()
    {
        var suffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        await using var factory = await AccessAndBillingTestHelpers.CreateFactoryWithAdminAsync(fixture, suffix);
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Cf-Access-Jwt-Assertion", "pw-admin-jwt");
        var serviceId = await CreateAsync(client, "/api/v1/access/services", new { name = $"Legacy {suffix}", category = "General" });
        var accountId = await CreateAsync(client, "/api/v1/access/service-accounts",
            new { serviceId, accountIdentifier = $"legacy-{suffix}", displayLabel = "Legacy", isSharedAccount = false });
        await using (var cmd = fixture.DataSource.CreateCommand(
            "UPDATE access.service_accounts SET credential_vault_ref = 'env://EDUQUEST_DB_CONNECTION_STRING' WHERE id = $1"))
        {
            cmd.Parameters.AddWithValue(Guid.Parse(accountId));
            Assert.Equal(1, await cmd.ExecuteNonQueryAsync());
        }

        var employeeId = await SeedEmployeeLinkedToAdminAsync(factory, client, suffix);
        var assignmentId = await CreateAsync(client, "/api/v1/access/assignments/grant",
            new { serviceAccountId = accountId, employeeId, accessRole = "Editor" }, "assignmentId");
        using var refused = await SendAsync(client, HttpMethod.Post, $"/api/v1/access/assignments/{assignmentId}/credential-releases", new { });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, refused.StatusCode);
        Assert.Contains("SERVICE_ACCOUNT_NO_VAULT_REFERENCE", await refused.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    private async Task AssertNotRecordedAsync(string password)
    {
        var plainHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(password)));
        foreach (var table in new[]
        {
            "access.service_account_passwords", "access.service_accounts", "governance.audit_events", "governance.audit_changes",
            "governance.record_versions", "outbox.outbox_messages", "outbox.idempotency_records"
        })
        {
            await using var cmd = fixture.DataSource.CreateCommand(
                $"SELECT count(*) FROM {table} t WHERE strpos(t::text, $1) > 0 OR strpos(t::text, $2) > 0 OR strpos(upper(t::text), $3) > 0");
            cmd.Parameters.AddWithValue(password);
            cmd.Parameters.AddWithValue(Convert.ToHexString(Encoding.UTF8.GetBytes(password)).ToLowerInvariant());
            cmd.Parameters.AddWithValue(plainHash);
            Assert.Equal(0L, await cmd.ExecuteScalarAsync());
        }
    }

    private static async Task<string> SeedEmployeeLinkedToAdminAsync(
        Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> factory, HttpClient client, string suffix)
    {
        var departmentId = await CreateAsync(client, "/api/v1/core/departments", new { name = $"Design {suffix}", description = "Design" });
        var employeeId = await CreateAsync(client, "/api/v1/core/employees", new
        {
            firstName = "Dana", lastName = $"Cruz{suffix}", workEmail = $"dana.{suffix}@eduquest.internal",
            departmentId, jobTitle = "Designer", startDate = "2026-01-01"
        });
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
        var email = $"abadmin-{suffix}@eduquest.internal".ToLowerInvariant();
        var admin = await db.ApplicationUsers.SingleAsync(u => u.NormalizedEmail == email);
        admin.UpdateProfile(admin.DisplayName, Guid.Parse(employeeId), LinkedEmploymentStanding.Active, null);
        await db.SaveChangesAsync();
        return employeeId;
    }

    private static async Task<long> RowVersionAsync(HttpClient client, string accountId) =>
        (await client.GetFromJsonAsync<JsonElement>($"/api/v1/access/service-accounts/{accountId}")).GetProperty("rowVersion").GetInt64();

    private static async Task<string> CreateAsync(HttpClient client, string url, object payload, string idProperty = "id") =>
        (await ExpectAsync(client, HttpMethod.Post, url, payload)).GetProperty(idProperty).GetString()!;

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
        request.Headers.Add("Idempotency-Key", $"pw-{Guid.CreateVersion7():N}");
        return await client.SendAsync(request);
    }
}
