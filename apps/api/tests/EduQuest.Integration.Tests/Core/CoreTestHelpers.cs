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

namespace EduQuest.Integration.Tests.Core;

internal static class CoreTestHelpers
{
    public static async Task<(WebApplicationFactory<Program> Factory, StaticCoreAdminJwtValidator CfStub)> CreateFactoryWithAdminAsync(
        PostgresTestFixture fixture,
        string suffix)
    {
        await using (var schemaCmd = fixture.DataSource.CreateCommand(
            "CREATE SCHEMA IF NOT EXISTS identity; CREATE SCHEMA IF NOT EXISTS governance; CREATE SCHEMA IF NOT EXISTS core;"))
        {
            await schemaCmd.ExecuteNonQueryAsync();
        }

        var cfStub = new StaticCoreAdminJwtValidator();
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

        var admin = ApplicationUser.Create(UserBusinessId.Create($"USR-C{suffix}"), $"coreadmin-{suffix}@eduquest.internal", "Core Admin");
        var role = Role.Create($"COREADMIN_{suffix}", "Core Admin", "Full Core access");
        var wildcardPerm = await db.Permissions.FirstOrDefaultAsync(p => p.Code == "*")
            ?? Permission.Create("*", "Core", "Wildcard test permission");
        var adminSession = admin.IssueSession("127.0.0.1", "TestHarness", TimeSpan.FromHours(1), DateTimeOffset.UtcNow);

        db.ApplicationUsers.Add(admin);
        db.Roles.Add(role);
        if (db.Entry(wildcardPerm).State == EntityState.Detached)
            db.Permissions.Add(wildcardPerm);
        await db.SaveChangesAsync();

        db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = wildcardPerm.Id });
        db.UserRoles.Add(new UserRole { ApplicationUserId = admin.Id, RoleId = role.Id, AssignedAtUtc = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync();

        cfStub.Register("core-admin-jwt", admin.NormalizedEmail, adminSession.Id);
        return (factory, cfStub);
    }

    public static async Task<HttpResponseMessage> PostIdempotentAsync(HttpClient client, string url, string keyPrefix, object payload)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(payload) };
        req.Headers.Add("Idempotency-Key", $"{keyPrefix}-{Guid.CreateVersion7():N}");
        return await client.SendAsync(req);
    }

    internal sealed class StaticCoreAdminJwtValidator : ICloudflareAccessJwtValidator
    {
        private readonly Dictionary<string, (string Subject, Guid SessionId)> _tokens = new(StringComparer.Ordinal);

        public void Register(string token, string subject, Guid sessionId) =>
            _tokens[token] = (subject, sessionId);

        public Task<CloudflareJwtValidationResult> ValidateAsync(string token, CancellationToken ct) =>
            Task.FromResult(_tokens.TryGetValue(token, out var entry)
                ? new CloudflareJwtValidationResult(true, entry.Subject, entry.Subject, entry.SessionId, [], [])
                : CloudflareJwtValidationResult.Invalid("CF_JWT_INVALID", "Unknown token."));
    }
}
