using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Features.Access.Accounts.Commands.CreateServiceAccount;
using EduQuest.Application.Features.Access.Accounts.Commands.RecordProviderVerification;
using EduQuest.Application.Features.Access.Assignments.Commands.GrantEmployeeAccess;
using EduQuest.Application.Features.Access.Services.Commands.CreateService;
using EduQuest.Application.Features.Billing.Payments.Commands.RecordPaymentTransaction;
using EduQuest.Application.Features.Billing.Payments.Commands.VoidPaymentTransaction;
using EduQuest.Application.Features.Billing.Subscriptions.Commands.CreateSubscription;
using EduQuest.Application.Features.Billing.Subscriptions.Commands.UpdateVerifiedNextDue;
using EduQuest.Application.Features.Core.Departments.Commands;
using EduQuest.Application.Features.Core.Employees.Commands;
using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Access.Assignments;
using EduQuest.Domain.Billing.Payments;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Core.Employees;
using EduQuest.Domain.Identity.AccessControl;
using EduQuest.Domain.Identity.Users;
using EduQuest.Infrastructure.Persistence.Context;
using EduQuest.Infrastructure.Persistence.Outbox;
using EduQuest.Integration.Tests.Fixtures;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace EduQuest.Integration.Tests.AccessBilling;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class AccessAndBillingIntegrationTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task SharedAccountProtection_OffboardingAccessFlag_VerifiedBillingGuard_AndAppendOnlyVoidLedger_ShouldWorkEndToEnd()
    {
        await using (var schemaCmd = fixture.DataSource.CreateCommand(
            "CREATE SCHEMA IF NOT EXISTS identity; CREATE SCHEMA IF NOT EXISTS governance; CREATE SCHEMA IF NOT EXISTS core; CREATE SCHEMA IF NOT EXISTS access; CREATE SCHEMA IF NOT EXISTS billing;"))
        {
            await schemaCmd.ExecuteNonQueryAsync();
        }

        var cfStub = new StaticAccessBillingJwtValidator();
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
        using (var scope = factory.Services.CreateScope())
        {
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
            {
                db.Permissions.Add(wildcardPerm);
            }

            await db.SaveChangesAsync();

            db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = wildcardPerm.Id });
            db.UserRoles.Add(new UserRole { ApplicationUserId = admin.Id, RoleId = role.Id, AssignedAtUtc = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();

            cfStub.Configure(admin.NormalizedEmail, adminSession.Id);
        }

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Cf-Access-Jwt-Assertion", "ab-admin-jwt");

        // 1. Seed Department + Employee
        DepartmentCreatedDto dept;
        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/core/departments")
        {
            Content = JsonContent.Create(new
            {
                businessId = $"DEPT-B{suffix}"[..16],
                name = $"Operations {suffix}",
                description = "Operations",
                parentDepartmentId = (Guid?)null
            })
        })
        {
            req.Headers.Add("Idempotency-Key", $"ab-dept-{Guid.CreateVersion7():N}");
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
            dept = (await resp.Content.ReadFromJsonAsync<DepartmentCreatedDto>())!;
        }

        EmployeeCreatedDto emp;
        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/core/employees")
        {
            Content = JsonContent.Create(new
            {
                businessId = $"EMP-B{suffix}"[..16],
                firstName = "Carlos",
                middleName = (string?)null,
                lastName = $"Reyes{suffix}",
                suffix = (string?)null,
                workEmail = $"carlos.reyes.{suffix}@eduquest.internal",
                departmentId = dept.Id,
                jobTitle = "Operations Lead",
                startDate = "2026-01-01"
            })
        })
        {
            req.Headers.Add("Idempotency-Key", $"ab-emp-{Guid.CreateVersion7():N}");
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
            emp = (await resp.Content.ReadFromJsonAsync<EmployeeCreatedDto>())!;
        }

        // 2. Create Service + Shared ServiceAccount + Provider Verification
        ServiceCreatedDto svc;
        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/access/services")
        {
            Content = JsonContent.Create(new
            {
                businessId = $"SVC-{suffix}",
                name = $"Google Workspace {suffix}",
                category = "Productivity",
                providerVendor = "Google",
                portalUrl = "https://admin.google.com",
                notes = "Corporate suite"
            })
        })
        {
            req.Headers.Add("Idempotency-Key", $"ab-svc-{Guid.CreateVersion7():N}");
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
            svc = (await resp.Content.ReadFromJsonAsync<ServiceCreatedDto>())!;
        }

        ServiceAccountCreatedDto account;
        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/access/service-accounts")
        {
            Content = JsonContent.Create(new
            {
                serviceId = svc.Id,
                accountIdentifier = $"ops-shared-{suffix}@eduquest.internal",
                displayLabel = "Shared Ops Inbox",
                isSharedAccount = true,
                credentialVaultRef = "dotenvx://OPS_SHARED_KEY"
            })
        })
        {
            req.Headers.Add("Idempotency-Key", $"ab-acc-{Guid.CreateVersion7():N}");
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
            account = (await resp.Content.ReadFromJsonAsync<ServiceAccountCreatedDto>())!;
        }

        ProviderVerificationRecordedDto verifiedAcc;
        using (var req = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/access/service-accounts/{account.Id}/verify")
        {
            Content = JsonContent.Create(new
            {
                verificationStatus = ProviderVerificationStatus.Verified,
                verificationNotes = "Verified active in Google Admin console.",
                expectedRowVersion = account.RowVersion
            })
        })
        {
            req.Headers.Add("Idempotency-Key", $"ab-veracc-{Guid.CreateVersion7():N}");
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            verifiedAcc = (await resp.Content.ReadFromJsonAsync<ProviderVerificationRecordedDto>())!;
        }

        // 3. GrantEmployeeAccess -> Employee 360 shows active entitlement
        EmployeeAccessGrantedDto assignment;
        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/access/assignments/grant")
        {
            Content = JsonContent.Create(new
            {
                serviceAccountId = account.Id,
                employeeId = emp.Id,
                accessRole = "Delegate"
            })
        })
        {
            req.Headers.Add("Idempotency-Key", $"ab-grant-{Guid.CreateVersion7():N}");
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
            assignment = (await resp.Content.ReadFromJsonAsync<EmployeeAccessGrantedDto>())!;
        }

        var profileBefore = await client.GetFromJsonAsync<Employee360ProfileDto>($"/api/v1/core/employees/{emp.Id}/360");
        Assert.NotNull(profileBefore?.Entitlements);
        Assert.Equal(1, profileBefore!.Entitlements!.ActiveAssignmentCount);

        // 4. SharedAccountProtectionPolicy blocks suspending shared account without explicit auditReason (422)
        using (var req = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/access/service-accounts/{account.Id}/status")
        {
            Content = JsonContent.Create(new
            {
                newStatus = ExternalAccountStatus.Suspended,
                auditReason = (string?)null,
                expectedRowVersion = verifiedAcc.RowVersion
            })
        })
        {
            req.Headers.Add("Idempotency-Key", $"ab-block-{Guid.CreateVersion7():N}");
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, resp.StatusCode);
            using var errDoc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            Assert.Equal("SHARED_ACCOUNT_PROTECTION_BLOCKED", errDoc.RootElement.GetProperty("errorCode").GetString());
        }

        // 5. Terminate employee -> Outbox -> EmployeeOffboardingAccessFlagHandler marks assignment PendingOffboarding
        using (var req = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/core/employees/{emp.Id}/status")
        {
            Content = JsonContent.Create(new
            {
                newStatus = EmploymentStatus.Terminated,
                endDate = "2026-11-26",
                auditReason = "Employee resigned cleanly.",
                expectedRowVersion = emp.RowVersion
            })
        })
        {
            req.Headers.Add("Idempotency-Key", $"ab-term-{Guid.CreateVersion7():N}");
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        }

        using (var outboxScope = factory.Services.CreateScope())
        {
            var processor = outboxScope.ServiceProvider.GetRequiredService<OutboxProcessor>();
            await processor.ProcessNextBatchAsync(batchSize: 50);
        }

        var profileAfter = await client.GetFromJsonAsync<Employee360ProfileDto>($"/api/v1/core/employees/{emp.Id}/360");
        Assert.NotNull(profileAfter?.Entitlements);
        Assert.Equal(0, profileAfter!.Entitlements!.ActiveAssignmentCount);
        Assert.Equal(1, profileAfter.Entitlements.PendingOffboardingCount);
        Assert.Equal(nameof(EmployeeAccessStatus.PendingOffboarding), profileAfter.Entitlements.Assignments.Single(a => a.AssignmentId == assignment.AssignmentId).Status);

        // 6. Billing: Unverified subscription blocks payment (422) -> verify -> payment succeeds (201) -> void inserts compensating entry
        SubscriptionCreatedDto sub;
        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/billing/subscriptions")
        {
            Content = JsonContent.Create(new
            {
                businessId = $"SUB-{suffix}",
                serviceId = svc.Id,
                planName = "Business Standard",
                cycle = BillingCycle.Monthly,
                expectedAmount = 1500.00m,
                currencyCode = "PHP"
            })
        })
        {
            req.Headers.Add("Idempotency-Key", $"ab-sub-{Guid.CreateVersion7():N}");
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
            sub = (await resp.Content.ReadFromJsonAsync<SubscriptionCreatedDto>())!;
        }

        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/billing/payments")
        {
            Content = JsonContent.Create(new
            {
                businessId = $"PAY-U{suffix}"[..16],
                subscriptionId = sub.Id,
                amount = 1500.00m,
                currencyCode = "PHP",
                periodStartDate = "2026-11-01",
                periodEndDate = "2026-11-30",
                paidOnDate = "2026-11-26",
                paymentMethod = "CorporateCard",
                referenceNumber = "INV-UNVERIFIED"
            })
        })
        {
            req.Headers.Add("Idempotency-Key", $"ab-payu-{Guid.CreateVersion7():N}");
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, resp.StatusCode);
            using var errDoc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
            Assert.Equal("SUBSCRIPTION_DUE_DATE_UNVERIFIED", errDoc.RootElement.GetProperty("errorCode").GetString());
        }

        using (var req = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/billing/subscriptions/{sub.Id}/verify-due")
        {
            Content = JsonContent.Create(new
            {
                verifiedNextDueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(3)).ToString("yyyy-MM-dd"),
                verificationStatus = BillingVerificationStatus.Verified,
                verificationNotes = "Checked vendor billing portal.",
                expectedRowVersion = sub.RowVersion
            })
        })
        {
            req.Headers.Add("Idempotency-Key", $"ab-versub-{Guid.CreateVersion7():N}");
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        }

        var dueSummary = await client.GetFromJsonAsync<IReadOnlyList<SubscriptionDueSummaryDto>>(
            $"/api/v1/billing/subscriptions/due-summary?subscriptionId={sub.Id}");
        Assert.NotNull(dueSummary);
        Assert.Equal(nameof(CalculatedDueStatus.DueSoon), dueSummary!.Single().CalculatedDueStatus);

        PaymentRecordedDto payment;
        using (var req = new HttpRequestMessage(HttpMethod.Post, "/api/v1/billing/payments")
        {
            Content = JsonContent.Create(new
            {
                businessId = $"PAY-{suffix}",
                subscriptionId = sub.Id,
                amount = 1500.00m,
                currencyCode = "PHP",
                periodStartDate = "2026-11-01",
                periodEndDate = "2026-11-30",
                paidOnDate = "2026-11-26",
                paymentMethod = "CorporateCard",
                referenceNumber = "INV-2026-11"
            })
        })
        {
            req.Headers.Add("Idempotency-Key", $"ab-pay-{Guid.CreateVersion7():N}");
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
            payment = (await resp.Content.ReadFromJsonAsync<PaymentRecordedDto>())!;
        }

        // Void payment -> inserts compensating VoidEntry row (original stays Recorded, double void returns 409)
        using (var req = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/billing/payments/{payment.Id}/void")
        {
            Content = JsonContent.Create(new
            {
                voidBusinessId = $"PAY-V{suffix}"[..16],
                auditReason = "Duplicate invoice entry discovered during reconciliation."
            })
        })
        {
            req.Headers.Add("Idempotency-Key", $"ab-void1-{Guid.CreateVersion7():N}");
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
            var voidDto = (await resp.Content.ReadFromJsonAsync<PaymentVoidedDto>())!;
            Assert.Equal(-1500.00m, voidDto.OffsettingAmount);
            Assert.Equal(nameof(PaymentStatus.VoidEntry), voidDto.EntryStatus);
        }

        using (var req = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/billing/payments/{payment.Id}/void")
        {
            Content = JsonContent.Create(new
            {
                voidBusinessId = $"PAY-W{suffix}"[..16],
                auditReason = "Duplicate void attempt should be blocked."
            })
        })
        {
            req.Headers.Add("Idempotency-Key", $"ab-void2-{Guid.CreateVersion7():N}");
            var resp = await client.SendAsync(req);
            Assert.Equal(HttpStatusCode.Conflict, resp.StatusCode);
        }

        var history = await client.GetFromJsonAsync<CursorPage<PaymentLedgerItemDto>>(
            $"/api/v1/billing/payments?subscriptionId={sub.Id}&limit=10");
        Assert.NotNull(history);
        Assert.Equal(2, history!.Items.Count);
        Assert.Equal(0m, history.Items.Sum(i => i.Amount));

        // 7. Verify PostgreSQL least-privilege append-only enforcement under eduquest_app (SQLSTATE 42501 insufficient_privilege)
        await using (var conn = await fixture.DataSource.OpenConnectionAsync())
        await using (var tx = await conn.BeginTransactionAsync())
        {
            await using (var roleCmd = new Npgsql.NpgsqlCommand("SET LOCAL ROLE eduquest_app;", conn, tx))
            {
                await roleCmd.ExecuteNonQueryAsync();
            }

            await using var mutatePaymentCmd = new Npgsql.NpgsqlCommand(
                "UPDATE billing.payments SET payment_method = 'Tampered';", conn, tx);
            var pgEx = await Assert.ThrowsAsync<Npgsql.PostgresException>(() => mutatePaymentCmd.ExecuteNonQueryAsync());
            Assert.Equal("42501", pgEx.SqlState);
        }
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
