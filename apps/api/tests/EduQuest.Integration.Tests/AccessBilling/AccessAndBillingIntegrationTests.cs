using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Features.Access.Accounts.Commands.CreateServiceAccount;
using EduQuest.Application.Features.Access.Accounts.Commands.RecordProviderVerification;
using EduQuest.Application.Features.Access.Assignments.Commands.GrantEmployeeAccess;
using EduQuest.Application.Features.Access.Services.Commands.CreateService;
using EduQuest.Application.Features.Billing.Payments.Commands.RecordPaymentTransaction;
using EduQuest.Application.Features.Billing.Payments.Commands.VoidPaymentTransaction;
using EduQuest.Application.Features.Billing.Subscriptions.Commands.CreateSubscription;
using EduQuest.Application.Features.Core.Departments.Commands;
using EduQuest.Application.Features.Core.Employees.Commands;
using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Access.Assignments;
using EduQuest.Domain.Billing.Payments;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Core.Employees;
using EduQuest.Infrastructure.Persistence.Outbox;
using EduQuest.Integration.Tests.Fixtures;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EduQuest.Integration.Tests.AccessBilling;

[Collection(PostgresIntegrationCollection.Name)]
public sealed class AccessAndBillingIntegrationTests(PostgresTestFixture fixture)
{
    [Fact]
    public async Task SharedAccountProtection_OffboardingAccessFlag_VerifiedBillingGuard_AndAppendOnlyVoidLedger_ShouldWorkEndToEnd()
    {
        var suffix = Guid.CreateVersion7().ToString("N")[..6].ToUpperInvariant();
        await using var factory = await AccessAndBillingTestHelpers.CreateFactoryWithAdminAsync(fixture, suffix);

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Cf-Access-Jwt-Assertion", "ab-admin-jwt");

        // 1. Seed Department + Employee
        var deptResp = await AccessAndBillingTestHelpers.PostIdempotentAsync(client, "/api/v1/core/departments", "ab-dept", new
        {
            businessId = $"DEPT-B{suffix}", name = $"Operations {suffix}", description = "Operations", parentDepartmentId = (Guid?)null
        });
        Assert.Equal(HttpStatusCode.Created, deptResp.StatusCode);
        var dept = (await deptResp.Content.ReadFromJsonAsync<DepartmentCreatedDto>())!;

        var empResp = await AccessAndBillingTestHelpers.PostIdempotentAsync(client, "/api/v1/core/employees", "ab-emp", new
        {
            businessId = $"EMP-B{suffix}", firstName = "Carlos", middleName = (string?)null, lastName = $"Reyes{suffix}",
            suffix = (string?)null, workEmail = $"carlos.reyes.{suffix}@eduquest.internal", departmentId = dept.Id,
            jobTitle = "Operations Lead", startDate = "2026-01-01"
        });
        Assert.Equal(HttpStatusCode.Created, empResp.StatusCode);
        var emp = (await empResp.Content.ReadFromJsonAsync<EmployeeCreatedDto>())!;

        // 2. Create Service + Shared ServiceAccount + Provider Verification
        var svcResp = await AccessAndBillingTestHelpers.PostIdempotentAsync(client, "/api/v1/access/services", "ab-svc", new
        {
            businessId = $"SVC-{suffix}", name = $"Google Workspace {suffix}", category = "Productivity",
            providerVendor = "Google", portalUrl = "https://admin.google.com", notes = "Corporate suite"
        });
        Assert.Equal(HttpStatusCode.Created, svcResp.StatusCode);
        var svc = (await svcResp.Content.ReadFromJsonAsync<ServiceCreatedDto>())!;

        var accResp = await AccessAndBillingTestHelpers.PostIdempotentAsync(client, "/api/v1/access/service-accounts", "ab-acc", new
        {
            serviceId = svc.Id, accountIdentifier = $"ops-shared-{suffix}@eduquest.internal",
            displayLabel = "Shared Ops Inbox", isSharedAccount = true, credentialVaultRef = "dotenvx://OPS_SHARED_KEY"
        });
        Assert.Equal(HttpStatusCode.Created, accResp.StatusCode);
        var account = (await accResp.Content.ReadFromJsonAsync<ServiceAccountCreatedDto>())!;

        var verAccResp = await AccessAndBillingTestHelpers.PostIdempotentAsync(client, $"/api/v1/access/service-accounts/{account.Id}/verify", "ab-veracc", new
        {
            verificationStatus = ProviderVerificationStatus.Verified,
            verificationNotes = "Verified active in Google Admin console.",
            expectedRowVersion = account.RowVersion
        });
        Assert.Equal(HttpStatusCode.OK, verAccResp.StatusCode);
        var verifiedAcc = (await verAccResp.Content.ReadFromJsonAsync<ProviderVerificationRecordedDto>())!;

        // 3. GrantEmployeeAccess -> Employee 360 shows active entitlement
        var grantResp = await AccessAndBillingTestHelpers.PostIdempotentAsync(client, "/api/v1/access/assignments/grant", "ab-grant", new
        {
            serviceAccountId = account.Id, employeeId = emp.Id, accessRole = "Delegate"
        });
        Assert.Equal(HttpStatusCode.Created, grantResp.StatusCode);
        var assignment = (await grantResp.Content.ReadFromJsonAsync<EmployeeAccessGrantedDto>())!;

        var profileBefore = await client.GetFromJsonAsync<Employee360ProfileDto>($"/api/v1/core/employees/{emp.Id}/360");
        Assert.Equal(1, profileBefore!.Entitlements!.ActiveAssignmentCount);

        // 4. SharedAccountProtectionPolicy blocks suspending shared account without explicit auditReason (422)
        var blockResp = await AccessAndBillingTestHelpers.PostIdempotentAsync(client, $"/api/v1/access/service-accounts/{account.Id}/status", "ab-block", new
        {
            newStatus = ExternalAccountStatus.Suspended, auditReason = (string?)null, expectedRowVersion = verifiedAcc.RowVersion
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, blockResp.StatusCode);
        using (var errDoc = JsonDocument.Parse(await blockResp.Content.ReadAsStringAsync()))
            Assert.Equal("SHARED_ACCOUNT_PROTECTION_BLOCKED", errDoc.RootElement.GetProperty("errorCode").GetString());

        // 5. Terminate employee -> Outbox -> EmployeeOffboardingAccessFlagHandler marks assignment PendingOffboarding
        var termResp = await AccessAndBillingTestHelpers.PostIdempotentAsync(client, $"/api/v1/core/employees/{emp.Id}/status", "ab-term", new
        {
            newStatus = EmploymentStatus.Terminated, endDate = "2026-11-26", auditReason = "Employee resigned cleanly.", expectedRowVersion = emp.RowVersion
        });
        Assert.Equal(HttpStatusCode.OK, termResp.StatusCode);

        using (var outboxScope = factory.Services.CreateScope())
            await outboxScope.ServiceProvider.GetRequiredService<OutboxProcessor>().ProcessNextBatchAsync(batchSize: 50);

        var profileAfter = await client.GetFromJsonAsync<Employee360ProfileDto>($"/api/v1/core/employees/{emp.Id}/360");
        Assert.Equal(0, profileAfter!.Entitlements!.ActiveAssignmentCount);
        Assert.Equal(1, profileAfter.Entitlements.PendingOffboardingCount);
        Assert.Equal(nameof(EmployeeAccessStatus.PendingOffboarding), profileAfter.Entitlements.Assignments.Single(a => a.AssignmentId == assignment.AssignmentId).Status);

        // 6. Billing: Unverified blocks payment (422) -> verify -> payment succeeds (201) -> void inserts compensating entry
        var subResp = await AccessAndBillingTestHelpers.PostIdempotentAsync(client, "/api/v1/billing/subscriptions", "ab-sub", new
        {
            businessId = $"SUB-{suffix}", serviceId = svc.Id, planName = "Business Standard",
            cycle = BillingCycle.Monthly, expectedAmount = 1500.00m, currencyCode = "PHP"
        });
        Assert.Equal(HttpStatusCode.Created, subResp.StatusCode);
        var sub = (await subResp.Content.ReadFromJsonAsync<SubscriptionCreatedDto>())!;

        var unverifiedPayResp = await AccessAndBillingTestHelpers.PostIdempotentAsync(client, "/api/v1/billing/payments", "ab-payu", new
        {
            businessId = $"PAY-U{suffix}", subscriptionId = sub.Id, amount = 1500.00m, currencyCode = "PHP",
            periodStartDate = "2026-11-01", periodEndDate = "2026-11-30", paidOnDate = "2026-11-26",
            paymentMethod = "CorporateCard", referenceNumber = "INV-UNVERIFIED"
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, unverifiedPayResp.StatusCode);
        using (var errDoc = JsonDocument.Parse(await unverifiedPayResp.Content.ReadAsStringAsync()))
            Assert.Equal("SUBSCRIPTION_DUE_DATE_UNVERIFIED", errDoc.RootElement.GetProperty("errorCode").GetString());

        var verSubResp = await AccessAndBillingTestHelpers.PostIdempotentAsync(client, $"/api/v1/billing/subscriptions/{sub.Id}/verify-due", "ab-versub", new
        {
            verifiedNextDueDate = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(3)).ToString("yyyy-MM-dd"),
            verificationStatus = BillingVerificationStatus.Verified,
            verificationNotes = "Checked vendor billing portal.",
            expectedRowVersion = sub.RowVersion
        });
        Assert.Equal(HttpStatusCode.OK, verSubResp.StatusCode);

        var dueSummary = await client.GetFromJsonAsync<IReadOnlyList<SubscriptionDueSummaryDto>>(
            $"/api/v1/billing/subscriptions/due-summary?subscriptionId={sub.Id}");
        Assert.Equal(nameof(CalculatedDueStatus.DueSoon), dueSummary!.Single().CalculatedDueStatus);

        var payResp = await AccessAndBillingTestHelpers.PostIdempotentAsync(client, "/api/v1/billing/payments", "ab-pay", new
        {
            businessId = $"PAY-{suffix}", subscriptionId = sub.Id, amount = 1500.00m, currencyCode = "PHP",
            periodStartDate = "2026-11-01", periodEndDate = "2026-11-30", paidOnDate = "2026-11-26",
            paymentMethod = "CorporateCard", referenceNumber = "INV-2026-11"
        });
        Assert.Equal(HttpStatusCode.Created, payResp.StatusCode);
        var payment = (await payResp.Content.ReadFromJsonAsync<PaymentRecordedDto>())!;

        var void1Resp = await AccessAndBillingTestHelpers.PostIdempotentAsync(client, $"/api/v1/billing/payments/{payment.Id}/void", "ab-void1", new
        {
            voidBusinessId = $"PAY-V{suffix}", auditReason = "Duplicate invoice entry discovered during reconciliation."
        });
        Assert.Equal(HttpStatusCode.Created, void1Resp.StatusCode);
        var voidDto = (await void1Resp.Content.ReadFromJsonAsync<PaymentVoidedDto>())!;
        Assert.Equal(-1500.00m, voidDto.OffsettingAmount);
        Assert.Equal(nameof(PaymentStatus.VoidEntry), voidDto.EntryStatus);

        var void2Resp = await AccessAndBillingTestHelpers.PostIdempotentAsync(client, $"/api/v1/billing/payments/{payment.Id}/void", "ab-void2", new
        {
            voidBusinessId = $"PAY-W{suffix}", auditReason = "Duplicate void attempt should be blocked."
        });
        Assert.Equal(HttpStatusCode.Conflict, void2Resp.StatusCode);

        var history = await client.GetFromJsonAsync<CursorPage<PaymentLedgerItemDto>>(
            $"/api/v1/billing/payments?subscriptionId={sub.Id}&limit=10");
        Assert.Equal(2, history!.Items.Count);
        Assert.Equal(0m, history.Items.Sum(i => i.Amount));

        // 7. Verify PostgreSQL least-privilege append-only enforcement under eduquest_app (SQLSTATE 42501)
        await using var conn = await fixture.DataSource.OpenConnectionAsync();
        await using var tx = await conn.BeginTransactionAsync();
        await using (var roleCmd = new Npgsql.NpgsqlCommand("SET LOCAL ROLE eduquest_app;", conn, tx))
            await roleCmd.ExecuteNonQueryAsync();
        await using var mutatePaymentCmd = new Npgsql.NpgsqlCommand(
            "UPDATE billing.payments SET payment_method = 'Tampered';", conn, tx);
        var pgEx = await Assert.ThrowsAsync<Npgsql.PostgresException>(() => mutatePaymentCmd.ExecuteNonQueryAsync());
        Assert.Equal("42501", pgEx.SqlState);
    }
}
