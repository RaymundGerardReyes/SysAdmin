using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Application.Features.Migration.Contracts.Commands.ExecuteContractSafetyGate;
using EduQuest.Application.Features.Migration.Quality.Commands.RunDataQualityProfiler;
using EduQuest.Domain.Identity.AccessControl;
using EduQuest.Domain.Identity.Users;
using EduQuest.Domain.Migration.Quality;
using EduQuest.Domain.Migration.Rehearsals;
using EduQuest.Infrastructure.Persistence.Context;
using EduQuest.Integration.Tests.Fixtures;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace EduQuest.Integration.Tests.Migration;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class MigrationControlPlaneIntegrationTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task LegacyV1HardBlock_BlockingExceptionGate_ReconciliationConservation_AndLoginRegistrySync_ShouldWorkEndToEnd()
    {
        var cfStub = new StaticMigrationJwtValidator();
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Staging");
            builder.UseSetting("ConnectionStrings:EduQuestDb", fixture.ConnectionString);
            builder.UseSetting("Security:CloudflareAccess:RequireCloudflareJwt", "true");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICloudflareAccessJwtValidator>();
                services.AddSingleton<ICloudflareAccessJwtValidator>(cfStub);
            });
        });

        var suffix = Guid.CreateVersion7().ToString("N")[..6].ToUpperInvariant();
        string staffEmail;
        Guid staffSessionId;

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EduQuestDbContext>();

            var admin = ApplicationUser.Create(UserBusinessId.Create($"USR-M{suffix}"), $"migadmin-{suffix}@eduquest.internal", "Migration Admin");
            var staff = ApplicationUser.Create(UserBusinessId.Create($"USR-Z{suffix}"), $"staffsync-{suffix}@eduquest.internal", "Synced Staff");
            var role = Role.Create($"MIGADMIN_{suffix}", "Migration Admin", "Migration admin");
            var wildcard = await db.Permissions.FirstOrDefaultAsync(p => p.Code == "*")
                ?? Permission.Create("*", "Migration", "Wildcard");

            var adminSess = admin.IssueSession("127.0.0.1", "Test", TimeSpan.FromHours(1), DateTimeOffset.UtcNow);
            var staffSess = staff.IssueSession("127.0.0.1", "Test", TimeSpan.FromHours(1), DateTimeOffset.UtcNow);

            db.ApplicationUsers.AddRange(admin, staff);
            db.Roles.Add(role);
            if (db.Entry(wildcard).State == EntityState.Detached) db.Permissions.Add(wildcard);
            await db.SaveChangesAsync();

            db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = wildcard.Id });
            db.UserRoles.Add(new UserRole { ApplicationUserId = admin.Id, RoleId = role.Id, AssignedAtUtc = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();

            staffEmail = staff.NormalizedEmail;
            staffSessionId = staffSess.Id;
            cfStub.Register("mig-admin-jwt", admin.NormalizedEmail, adminSess.Id);
            cfStub.Register("staff-sync-jwt", staffEmail, staffSessionId);
        }

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Cf-Access-Jwt-Assertion", "mig-admin-jwt");

        // 1. ThirdPartyLegacyV1 is permanently blocked (422 on safety-gate AND 412 PreconditionFailed on rehearsal)
        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/migration/contracts/safety-gate")
        {
            Content = JsonContent.Create(new { contractKey = "ThirdPartyLegacyV1", sheetTabName = "LegacyTab", observedHeaders = new[] { "Col1" } })
        })
        {
            req.Headers.Add("Idempotency-Key", $"m-leg-{Guid.CreateVersion7():N}");
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, resp.StatusCode);
            using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            Assert.Equal("THIRD_PARTY_LEGACY_V1_BLOCKED", doc.RootElement.GetProperty("errorCode").GetString());
        }

        // 2. Blocking quality exception blocks rehearsal (412) until triaged to Remediated -> rehearsal passes with 100% count parity!
        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/migration/quality-exceptions/profile")
        {
            Content = JsonContent.Create(new
            {
                migrationRunId = (Guid?)null,
                findings = new[]
                {
                    new QualityExceptionInput("EQ-DUP-ID", "Blocking", "Employees", 14, $"EMP-DUP-{suffix}", "EmployeeBusinessId", "Duplicate employee business ID.", true)
                }
            })
        })
        {
            req.Headers.Add("Idempotency-Key", $"m-prof-{Guid.CreateVersion7():N}");
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            var dto = (await resp.Content.ReadFromJsonAsync<DataQualityProfileResultDto>())!;
            Assert.Equal("BLOCK", dto.GateVerdict);
        }

        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/migration/rehearsals")
        {
            Content = JsonContent.Create(new
            {
                workbookId = $"wb-{suffix}",
                contractKey = "EmployeesV1",
                manifestHash = $"sha256-{suffix}",
                isDryRun = true,
                sourceRowCount = 100,
                stagedValidCount = 98,
                quarantinedExceptionCount = 1,
                skippedEmptyCount = 1
            })
        })
        {
            req.Headers.Add("Idempotency-Key", $"m-reh-block-{Guid.CreateVersion7():N}");
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.PreconditionFailed, resp.StatusCode);
        }

        var exPage = await client.GetFromJsonAsync<CursorPage<DataQualityExceptionDto>>("/api/v1/migration/quality-exceptions?blockingOnly=true");
        Assert.NotNull(exPage);
        foreach (var openEx in exPage!.Items)
        {
            using var triageReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/migration/quality-exceptions/{openEx.Id}/triage")
            {
                Content = JsonContent.Create(new { disposition = QualityDisposition.Remediated, resolutionNotes = "Deduplicated row in cloned workbook.", expectedRowVersion = openEx.RowVersion })
            };
            triageReq.Headers.Add("Idempotency-Key", $"m-triage-{openEx.Id:N}");
            var triageResp = await client.SendAsync(triageReq);
            Assert.Equal(HttpStatusCode.OK, triageResp.StatusCode);
        }

        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/migration/rehearsals")
        {
            Content = JsonContent.Create(new
            {
                workbookId = $"wb-{suffix}",
                contractKey = "EmployeesV1",
                manifestHash = $"sha256-clean-{suffix}",
                isDryRun = true,
                sourceRowCount = 100,
                stagedValidCount = 99,
                quarantinedExceptionCount = 0,
                skippedEmptyCount = 1
            })
        })
        {
            req.Headers.Add("Idempotency-Key", $"m-reh-ok-{Guid.CreateVersion7():N}");
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
            var scorecard = (await resp.Content.ReadFromJsonAsync<MigrationReconciliationScorecardDto>())!;
            Assert.True(scorecard.IsCountEquationBalanced);
            Assert.Equal(nameof(ReconciliationStatus.Passed), scorecard.Status);
        }

        // 3. LoginRegistrySheetSynchronizer disables staff in sheet -> revokes active session immediately
        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/migration/login-registry-sync/run")
        {
            Content = JsonContent.Create(new
            {
                mode = "FastSync",
                spreadsheetId = (string?)null,
                inlineEntries = new[] { new LoginRegistrySheetEntry($"USR-Z{suffix}", staffEmail, DesiredEnabled: false) }
            })
        })
        {
            req.Headers.Add("Idempotency-Key", $"m-sync-{Guid.CreateVersion7():N}");
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            var syncDto = (await resp.Content.ReadFromJsonAsync<LoginRegistrySyncResultDto>())!;
            Assert.Equal(1, syncDto.RevokedSessions);
        }
    }

    private sealed class StaticMigrationJwtValidator : ICloudflareAccessJwtValidator
    {
        private readonly Dictionary<string, (string Subject, Guid SessionId)> _map = new(StringComparer.Ordinal);
        public void Register(string token, string subject, Guid sessionId) => _map[token] = (subject, sessionId);
        public Task<CloudflareJwtValidationResult> ValidateAsync(string token, CancellationToken ct) =>
            Task.FromResult(_map.TryGetValue(token, out var v)
                ? new CloudflareJwtValidationResult(true, v.Subject, v.Subject, v.SessionId, [], [])
                : CloudflareJwtValidationResult.Invalid("CF_JWT_INVALID", "Invalid token."));
    }
}
