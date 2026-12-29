using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Domain.Identity.AccessControl;
using EduQuest.Domain.Identity.Users;
using EduQuest.Domain.Migration.Contracts;
using EduQuest.Infrastructure.Persistence.Context;
using EduQuest.Integration.Tests.Fixtures;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace EduQuest.Integration.Tests.Migration;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class ContractBaselineIntegrationTests(PostgresTestFixture fixture)
{
    private const string Key = "BillingMonitorV1";
    private const string WrongBaseline = "ec90aed192ba257e320dfadee381dff6";

    private static readonly string[] BillingHeaders =
        ["SubscriptionBusinessId", "ServiceBusinessId", "PlanName", "Cycle", "ExpectedAmount", "CurrencyCode", "VerifiedNextDueDate"];

    [Fact]
    public async Task WrongTabBaseline_IsNotTrusted_AndIsRepairedByCheckingTheRegisteredTab()
    {
        var jwt = new StaticJwtValidator();
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureStagingTestHost(fixture.ConnectionString);
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICloudflareAccessJwtValidator>();
                services.AddSingleton<ICloudflareAccessJwtValidator>(jwt);
            });
        });

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
            await SeedAdminAsync(db, jwt);

            // The record as found in real use: fingerprinted from another tab, yet stored as Valid.
            await db.ContractRegistrySnapshots.Where(c => c.ContractKey == Key).ExecuteDeleteAsync();
            var wrong = SchemaFingerprint.Create(WrongBaseline);
            db.ContractRegistrySnapshots.Add(ContractRegistrySnapshot.CreateOrEvaluate(
                Key, "Employees", "v1", wrong, wrong, SchemaContractStatus.Valid, DateTimeOffset.UtcNow));
            await db.SaveChangesAsync();
        }

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Cf-Access-Jwt-Assertion", "baseline-admin-jwt");

        // 1. The stored "Valid" is no longer reported or accepted by the gate.
        Assert.Equal("Unverified", (await GetContractAsync(client)).Status);
        Assert.Equal("SCHEMA_CONTRACT_RECHECK_REQUIRED", (await EvaluateGateAsync(factory)).FailureCode);

        // 2. Another tab is refused by both checks and changes nothing.
        foreach (var (path, body) in new (string, object)[]
        {
            ("safety-gate", new { contractKey = Key, sheetTabName = "Employees", observedHeaders = BillingHeaders }),
            ("inventory", Inventory("Employees", BillingHeaders))
        })
        {
            var (status, json) = await PostAsync(client, path, body);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, status);
            Assert.Equal("SCHEMA_CONTRACT_TAB_MISMATCH", json.GetProperty("errorCode").GetString());
        }
        Assert.Equal(WrongBaseline, (await GetContractAsync(client)).ExpectedFingerprint);

        // 3. Wrong columns on the right tab are blocked, even though this replaces the old baseline.
        var (_, drift) = await PostAsync(client, "safety-gate",
            new { contractKey = Key, sheetTabName = "BillingMonitor", observedHeaders = new[] { "Anything" } });
        Assert.Equal("BLOCK", drift.GetProperty("safetyVerdict").GetString());
        Assert.Contains("VerifiedNextDueDate", drift.GetProperty("message").GetString());
        Assert.Equal("DriftBlocked", (await GetContractAsync(client)).Status);

        // 4. The registered columns on the right tab repair the record.
        var (ok, report) = await PostAsync(client, "inventory", Inventory(" billingmonitor ", BillingHeaders));
        Assert.Equal(HttpStatusCode.OK, ok);
        Assert.Equal("Valid", report.GetProperty("tabs")[0].GetProperty("status").GetString());

        var repaired = await GetContractAsync(client);
        Assert.Equal("Valid", repaired.Status);
        Assert.Equal("BillingMonitor", repaired.SheetTabName);
        Assert.Equal(repaired.ObservedFingerprint, repaired.ExpectedFingerprint);
        Assert.NotEqual(SchemaContractGateStatus.DriftDetected, (await EvaluateGateAsync(factory)).Status);

        // 5. The audit trail keeps the baseline that was replaced.
        using var auditScope = factory.Services.CreateScope();
        var auditDb = auditScope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
        var replacedBaselines = await auditDb.AuditChanges.AsNoTracking()
            .Where(c => c.EntityType == nameof(ContractRegistrySnapshot)
                && c.FieldName == nameof(ContractRegistrySnapshot.ExpectedFingerprint))
            .Select(c => c.OldValueJson)
            .ToListAsync();
        Assert.Contains(replacedBaselines, old => old?.Contains(WrongBaseline, StringComparison.Ordinal) == true);
    }

    private static object Inventory(string tabName, string[] headers) =>
        new { workbookId = "wb-baseline", tabs = new[] { new { tabName, contractKey = Key, headers, nonEmptyRowCount = 3 } } };

    private static async Task<ContractRegistryStatusDto> GetContractAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<ContractRegistryStatusDto[]>("/api/v1/migration/contracts"))!
            .Single(c => c.ContractKey == Key);

    private static async Task<SchemaContractGateResult> EvaluateGateAsync(WebApplicationFactory<Program> factory)
    {
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ISchemaContractDetector>()
            .EvaluateAsync(Key, null, CancellationToken.None);
    }

    private static async Task<(HttpStatusCode Status, JsonElement Body)> PostAsync(HttpClient client, string path, object body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/migration/contracts/{path}")
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.Add("Idempotency-Key", $"baseline-{Guid.CreateVersion7():N}");
        using var response = await client.SendAsync(request);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return (response.StatusCode, document.RootElement.Clone());
    }

    private static async Task SeedAdminAsync(EduQuestDbContext db, StaticJwtValidator jwt)
    {
        var suffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var admin = ApplicationUser.Create(UserBusinessId.Create($"USR-B{suffix}"), $"baseline-{suffix}@eduquest.internal", "Baseline Admin");
        var role = Role.Create($"BASELINE_{suffix}", "Baseline Admin", "Baseline admin");
        var wildcard = await db.Permissions.FirstOrDefaultAsync(p => p.Code == "*")
            ?? Permission.Create("*", "Migration", "Wildcard");
        var session = admin.IssueSession("127.0.0.1", "Test", TimeSpan.FromHours(1), DateTimeOffset.UtcNow);

        db.ApplicationUsers.Add(admin);
        db.Roles.Add(role);
        if (db.Entry(wildcard).State == EntityState.Detached) db.Permissions.Add(wildcard);
        await db.SaveChangesAsync();

        db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = wildcard.Id });
        db.UserRoles.Add(new UserRole { ApplicationUserId = admin.Id, RoleId = role.Id, AssignedAtUtc = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync();
        jwt.Register("baseline-admin-jwt", admin.NormalizedEmail, session.Id);
    }

    private sealed class StaticJwtValidator : ICloudflareAccessJwtValidator
    {
        private readonly Dictionary<string, (string Subject, Guid SessionId)> _map = new(StringComparer.Ordinal);
        public void Register(string token, string subject, Guid sessionId) => _map[token] = (subject, sessionId);
        public Task<CloudflareJwtValidationResult> ValidateAsync(string token, CancellationToken ct) =>
            Task.FromResult(_map.TryGetValue(token, out var v)
                ? new CloudflareJwtValidationResult(true, v.Subject, v.Subject, v.SessionId, [], [])
                : CloudflareJwtValidationResult.Invalid("CF_JWT_INVALID", "Invalid token."));
    }
}
