using System.Net;
using System.Security.Cryptography;
using System.Text;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Identity.AccessControl;
using EduQuest.Domain.Identity.Users;
using EduQuest.Infrastructure.Persistence.Context;
using EduQuest.Infrastructure.ZohoBigin;
using EduQuest.Integration.Tests.Fixtures;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EduQuest.Integration.Tests.Integrations;

internal sealed class ZohoBiginStubHttpHandler : HttpMessageHandler
{
    public Func<HttpRequestMessage, HttpResponseMessage>? CustomResponder { get; set; }
    public List<HttpRequestMessage> Requests { get; } = [];
    public bool AdminProfile { get; set; } = true;
    public bool LegacyCallsSchema { get; set; }
    public bool NotesForbidden { get; set; }
    public bool TasksServerError { get; set; }
    public bool ScopeMismatchOnTasks { get; set; }
    public bool OAuthRefreshError { get; set; }
    public string TaskModifiedTime { get; set; } = "2026-12-30T09:00:00+08:00";
    public string DeletedTasksJson { get; set; } = """{"data":[],"info":{"more_records":false}}""";

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Requests.Add(request);
        if (CustomResponder is not null) return Task.FromResult(CustomResponder(request));

        var url = request.RequestUri!.ToString();
        if (url.Contains("/oauth/v2/token/revoke", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));

        if (url.Contains("/oauth/v2/token", StringComparison.OrdinalIgnoreCase))
        {
            if (OAuthRefreshError)
                return Task.FromResult(JsonResp("""{"error":"invalid_code","error_description":"revoked"}"""));
            return Task.FromResult(JsonResp("""{"access_token":"zbigin-access-live","refresh_token":"zbigin-refresh-live","expires_in":3600,"api_domain":"https://www.zohoapis.com","scope":"ZohoBigin.modules.tasks.READ,ZohoBigin.modules.events.READ,ZohoBigin.modules.calls.READ"}"""));
        }

        if (url.Contains("/bigin/v2/org", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(JsonResp("""{"org":[{"id":"ORG-1","company_name":"EduQuest Bigin","time_zone":"Asia/Manila","license_details":{"paid":true,"paid_type":"Express"}}]}"""));

        if (url.Contains("/bigin/v2/users?type=CurrentUser", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(JsonResp("""{"users":[{"id":"U-ADMIN","email":"admin@bigin.edu","full_name":"Bigin Admin","profile":{"id":"P-1","name":"__PROF__"}}]}""".Replace("__PROF__", AdminProfile ? "Administrator" : "Standard")));

        if (url.Contains("/bigin/v2/users", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(JsonResp("""{"users":[{"id":"U-1","full_name":"Ana Reyes","email":"ana@eduquest.internal"}],"info":{"more_records":false}}"""));

        if (url.Contains("/bigin/v2/settings/fields?module=Calls", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(JsonResp(LegacyCallsSchema
                ? """{"fields":[{"api_name":"Subject"},{"api_name":"Who_Id"},{"api_name":"What_Id"},{"api_name":"Modified_Time"}]}"""
                : """{"fields":[{"api_name":"Subject"},{"api_name":"Contact_Name"},{"api_name":"Related_To"},{"api_name":"Modified_Time"}]}"""));

        if (url.Contains("/bigin/v2/settings/fields", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(JsonResp("""{"fields":[{"api_name":"Subject"},{"api_name":"Event_Title"},{"api_name":"Due_Date"},{"api_name":"Status"},{"api_name":"Owner"},{"api_name":"Related_To"},{"api_name":"Created_By"},{"api_name":"Created_Time"},{"api_name":"Modified_By"},{"api_name":"Modified_Time"}]}"""));

        if (url.Contains("/bigin/v2/settings/layouts", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(JsonResp("""{"layouts":[{"id":"L-1","name":"Schools Pipeline"}]}"""));

        if (url.Contains("/actions/count", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(JsonResp("""{"count":1}"""));

        if (url.Contains("/Tasks/deleted", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(JsonResp(DeletedTasksJson));

        if (url.Contains("/deleted", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));

        if (url.Contains("/bigin/v2/Pipelines", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(JsonResp("""{"data":[{"id":"P-1","Deal_Name":"Metro School Renewal","Account_Name":{"id":"A-1","name":"Metro High"},"Pipeline":{"id":"PL-1","name":"Schools"},"Sub_Pipeline":"Renewal","Contact_Name":{"id":"C-1","name":"Principal Cruz"},"Stage":"Proposal","Modified_Time":"2026-12-30T08:00:00+08:00"}],"info":{"more_records":false}}"""));

        if (url.Contains("/bigin/v2/Contacts", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(JsonResp("""{"data":[{"id":"C-1","Full_Name":"Principal Cruz","Email":"cruz@metro.edu","Account_Name":{"id":"A-1","name":"Metro High"},"Modified_Time":"2026-12-30T08:00:00+08:00"}],"info":{"more_records":false}}"""));

        if (url.Contains("/bigin/v2/Accounts", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(JsonResp("""{"data":[{"id":"A-1","Account_Name":"Metro High","Modified_Time":"2026-12-30T08:00:00+08:00"}],"info":{"more_records":false}}"""));

        if (url.Contains("/bigin/v2/Notes", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(NotesForbidden
                ? new HttpResponseMessage(HttpStatusCode.Forbidden) { Content = new StringContent("""{"code":"NO_PERMISSION","message":"No notes scope"}""", Encoding.UTF8, "application/json") }
                : JsonResp("""{"data":[{"id":"N-1","Note_Title":"Followup Note","Note_Content":"Met dean","$se_module":"Accounts","Parent_Id":{"id":"A-1","name":"Metro High"},"Owner":{"id":"U-1","name":"Ana Reyes"},"Created_By":{"id":"U-1","name":"Ana Reyes"},"Created_Time":"2026-12-30T11:00:00+08:00","Modified_By":{"id":"U-1","name":"Ana Reyes"},"Modified_Time":"2026-12-30T11:00:00+08:00"}],"info":{"more_records":false}}"""));

        if (url.Contains("/bigin/v2/Tasks", StringComparison.OrdinalIgnoreCase))
        {
            if (request.Headers.Contains("If-Modified-Since") && url.Contains("per_page=1", StringComparison.Ordinal))
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotModified));
            if (ScopeMismatchOnTasks)
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized) { Content = new StringContent("""{"code":"OAUTH_SCOPE_MISMATCH","message":"Missing tasks scope"}""", Encoding.UTF8, "application/json") });
            if (TasksServerError)
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError) { Content = new StringContent("""{"code":"INTERNAL_ERROR","message":"Bigin 500"}""", Encoding.UTF8, "application/json") });
            return Task.FromResult(JsonResp("""{"data":[{"id":"T-1","Subject":"School Visit Metro High","Status":"Not Started","Priority":"High","Due_Date":"2027-01-02","$related_module":"Deals","Related_To":{"id":"P-1","name":"Metro School Renewal"},"Owner":{"id":"U-1","name":"Ana Reyes"},"Created_By":{"id":"U-1","name":"Ana Reyes"},"Created_Time":"2026-12-30T09:00:00+08:00","Modified_By":{"id":"U-1","name":"Ana Reyes"},"Modified_Time":"__MOD__"}],"info":{"more_records":false}}""".Replace("__MOD__", TaskModifiedTime)));
        }

        if (url.Contains("/bigin/v2/Events", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(JsonResp("""{"data":[{"id":"E-1","Event_Title":"Campus Visit Briefing","Start_DateTime":"2027-01-03T10:00:00+08:00","$related_module":"Deals","Related_To":{"id":"P-1","name":"Metro School Renewal"},"Owner":{"id":"U-1","name":"Ana Reyes"},"Created_By":{"id":"U-1","name":"Ana Reyes"},"Created_Time":"2026-12-30T10:00:00+08:00","Modified_By":{"id":"U-1","name":"Ana Reyes"},"Modified_Time":"2026-12-30T10:00:00+08:00"}],"info":{"more_records":false}}"""));

        if (url.Contains("/bigin/v2/Calls", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(JsonResp("""{"data":[{"id":"C-10","Subject":"Discovery Call","Call_Type":"Outbound","Call_Start_Time":"2026-12-30T10:30:00+08:00","$related_module":"Deals","Related_To":{"id":"P-1","name":"Metro School Renewal"},"Contact_Name":{"id":"C-1","name":"Principal Cruz"},"Owner":{"id":"U-1","name":"Ana Reyes"},"Created_By":{"id":"U-1","name":"Ana Reyes"},"Created_Time":"2026-12-30T10:35:00+08:00","Modified_By":{"id":"U-1","name":"Ana Reyes"},"Modified_Time":"2026-12-30T10:35:00+08:00"}],"info":{"more_records":false}}"""));

        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NoContent));
    }

    private static HttpResponseMessage JsonResp(string json) =>
        new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
}

internal sealed class ZohoBiginTestHost : IAsyncDisposable
{
    public WebApplicationFactory<Program> Factory { get; }
    public ZohoBiginStubHttpHandler StubHandler { get; } = new();
    public StaticJwtStub JwtStub { get; } = new();
    public string AesKeyBase64 { get; } = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    public ZohoBiginTestHost(PostgresTestFixture fixture, bool enabled = true)
    {
        ZohoBiginOAuthService.ResetThrottleWindowForTests();
        var stubClient = new HttpClient(StubHandler);
        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureStagingTestHost(fixture.ConnectionString);
            builder.ConfigureAppConfiguration((_, cfg) => cfg.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Integrations:ZohoBigin:Enabled"] = enabled ? "true" : "false",
                ["Integrations:ZohoBigin:ClientId"] = "zoho-test-client-id",
                ["Integrations:ZohoBigin:RedirectUri"] = "http://localhost:3000/reporting/crm-intelligence",
                ["Integrations:ZohoBigin:IncludeNotesModule"] = "true",
                ["ZOHO_BIGIN_OAUTH_CLIENT_SECRET"] = "zoho-test-secret",
                ["ZOHO_BIGIN_TOKEN_ENCRYPTION_KEY"] = AesKeyBase64
            }));
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICloudflareAccessJwtValidator>();
                services.AddSingleton<ICloudflareAccessJwtValidator>(JwtStub);
                services.RemoveAll<ISecretVaultResolver>();
                services.AddSingleton<ISecretVaultResolver>(new StaticVaultStub(AesKeyBase64));
                services.RemoveAll<IHttpClientFactory>();
                services.AddSingleton<IHttpClientFactory>(new SingleClientFactory(stubClient));
            });
        });
    }

    public async Task ResetBiginTablesAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
        await db.Database.ExecuteSqlRawAsync(
            "TRUNCATE TABLE integrations.zoho_bigin_audit_events, integrations.zoho_bigin_activity_snapshots, integrations.zoho_bigin_parent_cache, integrations.zoho_bigin_connections RESTART IDENTITY CASCADE;");
    }

    public async Task<(HttpClient Client, Guid UserId)> CreateAuthedClientAsync(string[] permissions)
    {
        var suffix = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var token = $"zb-jwt-{suffix}";
        Guid userId;
        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
            var user = ApplicationUser.Create(UserBusinessId.Create($"USR-Z{suffix}"), $"zb-{suffix}@eduquest.internal", $"ZB {suffix}");
            var role = Role.Create($"ZB_{suffix}", $"ZB {suffix}", "Test role");
            var sess = user.IssueSession("127.0.0.1", "Test", TimeSpan.FromHours(1), DateTimeOffset.UtcNow);
            db.ApplicationUsers.Add(user);
            db.Roles.Add(role);
            await db.SaveChangesAsync();

            foreach (var code in permissions)
            {
                var perm = await db.Permissions.FirstOrDefaultAsync(p => p.Code == code)
                    ?? Permission.Create(code, "Integrations", code);
                if (db.Entry(perm).State == EntityState.Detached) { db.Permissions.Add(perm); await db.SaveChangesAsync(); }
                db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = perm.Id });
            }
            db.UserRoles.Add(new UserRole { ApplicationUserId = user.Id, RoleId = role.Id, AssignedAtUtc = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();
            JwtStub.Register(token, user.NormalizedEmail, sess.Id);
            userId = user.Id;
        }
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Add("Cf-Access-Jwt-Assertion", token);
        return (client, userId);
    }

    public ValueTask DisposeAsync() => Factory.DisposeAsync();

    private sealed class SingleClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    private sealed class StaticVaultStub(string aesKey) : ISecretVaultResolver
    {
        public Task<string> ResolveSecretAsync(CredentialVaultReference vaultReference, CancellationToken ct) =>
            Task.FromResult(vaultReference.ToString().Contains("ENCRYPTION_KEY", StringComparison.OrdinalIgnoreCase) ? aesKey : "zoho-test-secret");
    }

    internal sealed class StaticJwtStub : ICloudflareAccessJwtValidator
    {
        private readonly Dictionary<string, (string Email, Guid Sid)> _map = new(StringComparer.Ordinal);
        public void Register(string token, string email, Guid sid) => _map[token] = (email, sid);
        public Task<CloudflareJwtValidationResult> ValidateAsync(string token, CancellationToken ct) =>
            Task.FromResult(_map.TryGetValue(token, out var v)
                ? new CloudflareJwtValidationResult(true, v.Email, v.Email, v.Sid, [], [])
                : CloudflareJwtValidationResult.Invalid("CF_JWT_INVALID", "Unknown token."));
    }
}
