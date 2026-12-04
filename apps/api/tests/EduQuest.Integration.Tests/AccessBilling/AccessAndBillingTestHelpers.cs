using System.Net.Http.Json;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Identity.AccessControl;
using EduQuest.Domain.Identity.Users;
using EduQuest.Infrastructure.Persistence.Context;
using EduQuest.Integration.Tests.Fixtures;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EduQuest.Integration.Tests.AccessBilling;

internal static class AccessAndBillingTestHelpers
{
    public static async Task<WebApplicationFactory<Program>> CreateFactoryWithAdminAsync(
        PostgresTestFixture fixture,
        string suffix)
    {
        await using (var schemaCmd = fixture.DataSource.CreateCommand(
            "CREATE SCHEMA IF NOT EXISTS identity; CREATE SCHEMA IF NOT EXISTS governance; CREATE SCHEMA IF NOT EXISTS core; CREATE SCHEMA IF NOT EXISTS access; CREATE SCHEMA IF NOT EXISTS billing;"))
        {
            await schemaCmd.ExecuteNonQueryAsync();
        }

        var cfStub = new StaticAccessBillingJwtValidator();
        var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureStagingTestHost(fixture.ConnectionString);
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICloudflareAccessJwtValidator>();
                services.AddSingleton<ICloudflareAccessJwtValidator>(cfStub);
            });
        });

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EduQuestDbContext>();
        await db.Database.EnsureCreatedAsync();

        var admin = ApplicationUser.Create(UserBusinessId.Create($"USR-B{suffix}"), $"abadmin-{suffix}@eduquest.internal", "Access Billing Admin");
        var role = Role.Create($"ABADMIN_{suffix}", "Access Billing Admin", "Full Access & Billing rights");
        var wildcardPerm = await db.Permissions.FirstOrDefaultAsync(p => p.Code == "*")
            ?? Permission.Create("*", "AccessBilling", "Wildcard test permission");
        var adminSession = admin.IssueSession("127.0.0.1", "TestHarness", TimeSpan.FromHours(1), DateTimeOffset.UtcNow);

        db.ApplicationUsers.Add(admin);
        db.Roles.Add(role);
        if (db.Entry(wildcardPerm).State == EntityState.Detached)
            db.Permissions.Add(wildcardPerm);
        await db.SaveChangesAsync();

        db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = wildcardPerm.Id });
        db.UserRoles.Add(new UserRole { ApplicationUserId = admin.Id, RoleId = role.Id, AssignedAtUtc = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync();

        cfStub.Configure(admin.NormalizedEmail, adminSession.Id);
        return factory;
    }

    public static async Task<HttpResponseMessage> PostIdempotentAsync(HttpClient client, string url, string keyPrefix, object payload)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(payload) };
        req.Headers.Add("Idempotency-Key", $"{keyPrefix}-{Guid.CreateVersion7():N}");
        return await client.SendAsync(req);
    }

    private sealed class StaticAccessBillingJwtValidator : ICloudflareAccessJwtValidator
    {
        private string _subject = string.Empty;
        private Guid _sessionId;

        public void Configure(string subject, Guid sessionId)
        {
            _subject = subject;
            _sessionId = sessionId;
        }

        public Task<CloudflareJwtValidationResult> ValidateAsync(string token, CancellationToken ct) =>
            Task.FromResult(new CloudflareJwtValidationResult(true, _subject, _subject, _sessionId, [], []));
    }
}
