using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Identity.AccessControl;
using EduQuest.Domain.Identity.Users;
using EduQuest.Infrastructure.BackgroundWorkers;
using EduQuest.Infrastructure.Persistence.Context;
using EduQuest.Infrastructure.ZohoExpense;
using EduQuest.Integration.Tests.Fixtures;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace EduQuest.Integration.Tests.Billing;

/// <summary>The real API and database, with a clock the test controls and an in-memory Zoho.</summary>
internal sealed class BillingWorld : IAsyncDisposable
{
    private readonly PostgresTestFixture _fixture;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly TokenTable _tokens = new();
    private readonly string _suffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
    private int _users;

    private BillingWorld(PostgresTestFixture fixture, bool enabled, string? role)
    {
        _fixture = fixture;
        var connection = role is null ? fixture.ConnectionString : $"{fixture.ConnectionString};Options=-c role={role}";
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureStagingTestHost(connection);
            builder.UseSetting("Integrations:ZohoExpense:Enabled", enabled.ToString());
            builder.UseSetting("Integrations:ZohoExpense:BaseUrl", "http://localhost:9/expense/v1");
            builder.UseSetting("Integrations:ZohoExpense:OrganizationId", "org-1");
            builder.UseSetting("Integrations:ZohoExpense:CategoryIds:SP-001", "cat-1");
            builder.UseSetting("Integrations:ZohoExpense:CategoryIds:SP-002", "cat-2");
            builder.UseSetting("Integrations:ZohoExpense:CurrencyIds:PHP", "cur-1");
            builder.ConfigureServices(services =>
            {
                // Tests start each sweep themselves, so EduQuest's own timers must not run.
                foreach (var worker in services.Where(d => d.ServiceType == typeof(IHostedService) && IsOurs(d)).ToArray())
                    services.Remove(worker);
                services.RemoveAll<ICloudflareAccessJwtValidator>();
                services.AddSingleton<ICloudflareAccessJwtValidator>(_tokens);
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(Clock);
                services.AddHttpClient(ZohoExpenseClient.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => Zoho);
            });
        });
    }

    public ManualTimeProvider Clock { get; } = new(new DateTimeOffset(2027, 3, 1, 4, 0, 0, TimeSpan.Zero));
    public DateOnly Today => DateOnly.FromDateTime(Clock.Now.UtcDateTime);
    public InMemoryZoho Zoho { get; } = new();
    public HttpClient Admin { get; private set; } = null!;
    public IServiceProvider Services => _factory.Services;
    public PurchaseRequestSchedulerWorker Worker => Services.GetRequiredService<PurchaseRequestSchedulerWorker>();

    public static async Task<BillingWorld> CreateAsync(PostgresTestFixture fixture, bool enabled = true, string? role = null)
    {
        // The database is shared by every test, so earlier bills and rules must be out of the way.
        await using (var cmd = fixture.DataSource.CreateCommand("""
            UPDATE billing.subscriptions SET status = 3;
            UPDATE billing.purchase_requests SET status = 8 WHERE status NOT IN (5, 8);
            DELETE FROM notifications.notification_rules WHERE trigger_type = 4;
            """))
        {
            await cmd.ExecuteNonQueryAsync();
        }

        var world = new BillingWorld(fixture, enabled, role);
        world.Admin = await world.SignInAsync("*");
        return world;
    }

    public async Task<HttpClient> SignInAsync(params string[] permissions)
    {
        var name = $"{_suffix}{++_users}";
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
        var user = ApplicationUser.Create(UserBusinessId.Create($"USR-W{name}"), $"world-{name.ToLowerInvariant()}@eduquest.internal", $"World User {name}");
        var userRole = Role.Create($"WORLD_{name}", "World role", "Test role");
        var session = user.IssueSession("127.0.0.1", "TestHarness", TimeSpan.FromDays(3650), Clock.Now);
        db.ApplicationUsers.Add(user);
        db.Roles.Add(userRole);
        await db.SaveChangesAsync();
        db.UserRoles.Add(new UserRole { ApplicationUserId = user.Id, RoleId = userRole.Id, AssignedAtUtc = Clock.Now });
        foreach (var code in permissions)
        {
            var permission = await db.Permissions.FirstOrDefaultAsync(p => p.Code == code)
                ?? db.Permissions.Add(Permission.Create(code, "Test", "Test permission")).Entity;
            await db.SaveChangesAsync();
            db.RolePermissions.Add(new RolePermission { RoleId = userRole.Id, PermissionId = permission.Id });
        }

        await db.SaveChangesAsync();
        _tokens.Known[name] = (user.NormalizedEmail, session.Id);
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("Cf-Access-Jwt-Assertion", name);
        return client;
    }

    public HttpClient Anonymous() => _factory.CreateClient();

    /// <summary>An active monthly bill of PHP 11,269.44 with complete purchase request details.</summary>
    public async Task<Guid> AddBillAsync(
        int dueInDays = 5, int? reminder = null, int? request = null, bool automatic = true,
        decimal amount = 11269.44m, string currency = "PHP", string? category = "SP-001", string? supplier = "Zoho")
    {
        var service = await ExpectAsync(HttpMethod.Post, "/api/v1/access/services",
            new { name = $"Service {Guid.NewGuid():N}"[..20], category = "CRM", providerVendor = "Zoho" });
        var created = await ExpectAsync(HttpMethod.Post, "/api/v1/billing/subscriptions",
            new { serviceId = service.GetProperty("id").GetGuid(), planName = "Premier", cycle = 1, expectedAmount = amount, currencyCode = currency });
        var id = created.GetProperty("id").GetGuid();
        await SetDueDateAsync(id, Today.AddDays(dueInDays));
        await SaveDetailsAsync(id, reminder, request, automatic, category, supplier);
        return id;
    }

    public async Task SetDueDateAsync(Guid id, DateOnly due) =>
        await ExpectAsync(HttpMethod.Post, $"/api/v1/billing/subscriptions/{id}/verify-due",
            new { verifiedNextDueDate = due, verificationStatus = 1, expectedRowVersion = await VersionAsync(id) });

    public async Task SaveDetailsAsync(
        Guid id, int? reminder = null, int? request = null, bool automatic = true, string? category = "SP-001", string? supplier = "Zoho")
    {
        var url = $"/api/v1/billing/subscriptions/{id}/purchase-request";
        var version = (await GetAsync(url)).GetProperty("rowVersion").GetInt64();
        await ExpectAsync(HttpMethod.Put, url, Details(version, reminder, request, automatic, category, supplier));
    }

    public static object Details(
        long version, int? reminder = null, int? request = null, bool automatic = true, string? category = "SP-001", string? supplier = "Zoho") =>
        new
        {
            categoryName = category, supplierName = supplier, vatStatus = 2, expectedRowVersion = version,
            reminderDays = reminder, requestDays = request, createAutomatically = automatic
        };

    public async Task EditPlanAsync(Guid id, decimal amount) =>
        await ExpectAsync(HttpMethod.Put, $"/api/v1/billing/subscriptions/{id}",
            new { planName = "Premier", cycle = 1, expectedAmount = amount, currencyCode = "PHP", expectedRowVersion = await VersionAsync(id) });

    public async Task ChangeStatusAsync(Guid id, int status) =>
        await ExpectAsync(HttpMethod.Post, $"/api/v1/billing/subscriptions/{id}/status",
            new { newStatus = status, expectedRowVersion = await VersionAsync(id), auditReason = "Changed by a test" });

    public Task SetRuleAsync(int leadDays, bool enabled = true, long? version = null) =>
        ExpectAsync(HttpMethod.Put, "/api/v1/notifications/rules", new
        {
            code = "RULE-SUB-DUE-SOON", name = "Subscription due soon", triggerType = 4, leadDays, severity = 2,
            targetRoleOrScope = "*", isEnabled = enabled, expectedRowVersion = version
        });

    public async Task<Guid> PayAsync(Guid id, DateOnly from)
    {
        var paid = await ExpectAsync(HttpMethod.Post, "/api/v1/billing/payments", new
        {
            subscriptionId = id, amount = 11269.44m, currencyCode = "PHP", periodStartDate = from,
            periodEndDate = from.AddMonths(1).AddDays(-1), paidOnDate = Today, paymentMethod = "Card"
        });
        return paid.GetProperty("id").GetGuid();
    }

    /// <summary>The row Overview would show for this bill, or null.</summary>
    public async Task<JsonElement?> DueRowAsync(Guid id)
    {
        var items = (await GetAsync("/api/v1/billing/payments-due")).GetProperty("items").EnumerateArray();
        return items.Where(i => i.GetProperty("subscriptionId").GetGuid() == id).Select(i => (JsonElement?)i).SingleOrDefault();
    }

    public async Task<JsonElement[]> RequestsAsync(Guid id) =>
        [.. (await GetAsync($"/api/v1/billing/subscriptions/{id}/purchase-requests")).EnumerateArray()];

    public async Task<string?> StatusAsync(Guid id) => (await RequestsAsync(id)).First().GetProperty("status").GetString();

    public Task<HttpResponseMessage> RetryAsync(HttpClient client, JsonElement request) =>
        SendAsync(client, HttpMethod.Post, $"/api/v1/billing/purchase-requests/{request.GetProperty("id").GetGuid()}/retry",
            new { expectedRowVersion = request.GetProperty("rowVersion").GetInt64() });

    public Task<JsonElement> GetAsync(string url) => Admin.GetFromJsonAsync<JsonElement>(url);

    public async Task<T> ScalarAsync<T>(string sql)
    {
        await using var cmd = _fixture.DataSource.CreateCommand(sql);
        return (T)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task<JsonElement> ExpectAsync(HttpMethod method, string url, object payload)
    {
        using var response = await SendAsync(Admin, method, url, payload);
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{method} {url} returned {(int)response.StatusCode}: {body}");
        return JsonDocument.Parse(body).RootElement.Clone();
    }

    public static async Task<HttpResponseMessage> SendAsync(
        HttpClient client, HttpMethod method, string url, object payload, string? idempotencyKey = "")
    {
        using var request = new HttpRequestMessage(method, url) { Content = JsonContent.Create(payload) };
        if (idempotencyKey is not null)
            request.Headers.Add("Idempotency-Key", idempotencyKey.Length > 0 ? idempotencyKey : $"world-{Guid.CreateVersion7():N}");
        return await client.SendAsync(request);
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    private async Task<long> VersionAsync(Guid id) =>
        (await GetAsync($"/api/v1/billing/subscriptions/{id}")).GetProperty("rowVersion").GetInt64();

    private static bool IsOurs(ServiceDescriptor descriptor) =>
        (descriptor.ImplementationType ?? descriptor.ImplementationFactory?.Method.DeclaringType)
        ?.FullName?.StartsWith("EduQuest.", StringComparison.Ordinal) == true;

    private sealed class TokenTable : ICloudflareAccessJwtValidator
    {
        public ConcurrentDictionary<string, (string Email, Guid SessionId)> Known { get; } = new();

        public Task<CloudflareJwtValidationResult> ValidateAsync(string token, CancellationToken ct) =>
            Task.FromResult(new CloudflareJwtValidationResult(true, Known[token].Email, Known[token].Email, Known[token].SessionId, [], []));
    }
}
