using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Access.Assignments;
using EduQuest.Domain.Access.Services;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Migration.Quality;
using EduQuest.Infrastructure.GoogleSheets.Adapters;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.GoogleSheets.Synchronization;

internal sealed class CanonicalAccessBillingCutoverApplier(EduQuestDbContext dbContext)
{
    public async Task<(int Source, int Valid, int Quarantined, int Skipped)> ApplyAsync(
        CanonicalWorkbookObservation observation,
        IReadOnlyDictionary<string, Guid> employeeIdsByBusinessId,
        string actorId,
        DateTimeOffset utcNow,
        List<CutoverProvenanceRecord> provenance,
        CancellationToken ct)
    {
        int source = 0, valid = 0, quarantined = 0, skipped = 0;

        var existingServices = await dbContext.Services.ToListAsync(ct);
        var servicesByBid = existingServices.ToDictionary(s => s.BusinessId.Value, StringComparer.OrdinalIgnoreCase);

        var existingAccounts = await dbContext.ServiceAccounts.ToListAsync(ct);
        var accountsByKey = existingAccounts.ToDictionary(
            a => $"{a.ServiceId:N}|{a.AccountIdentifier.Value}",
            StringComparer.OrdinalIgnoreCase);

        var existingAssignments = await dbContext.AccessAssignments
            .Where(a => a.Status != EmployeeAccessStatus.Removed)
            .ToListAsync(ct);
        var activeAssignKeys = existingAssignments
            .Select(a => $"{a.ServiceAccountId:N}|{a.EmployeeId:N}")
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var row in observation.ThirdPartyAccess)
        {
            source++;
            if (string.IsNullOrWhiteSpace(row.ServiceBusinessId) && string.IsNullOrWhiteSpace(row.AccountIdentifier))
            {
                skipped++;
                continue;
            }
            if (string.IsNullOrWhiteSpace(row.ServiceBusinessId) || string.IsNullOrWhiteSpace(row.AccountIdentifier))
            {
                await dbContext.DataQualityExceptions.AddAsync(DataQualityException.Create(null, "CUTOVER_MISSING_ACCESS_KEY", "Warning", "ThirdPartyServices", row.RowNumber, row.ServiceBusinessId, "ServiceBusinessId/AccountIdentifier", "Row omitted during cutover due to incomplete service/account key.", false), ct);
                quarantined++;
                continue;
            }

            if (!servicesByBid.TryGetValue(row.ServiceBusinessId, out var service))
            {
                service = Service.Create(
                    ServiceBusinessId.Create(row.ServiceBusinessId),
                    string.IsNullOrWhiteSpace(row.ServiceName) ? row.ServiceBusinessId : row.ServiceName,
                    string.IsNullOrWhiteSpace(row.Category) ? "General" : row.Category,
                    providerVendor: null,
                    portalUrl: null);
                await dbContext.Services.AddAsync(service, ct);
                servicesByBid[service.BusinessId.Value] = service;
            }

            var acctKey = $"{service.Id:N}|{row.AccountIdentifier}";
            if (!accountsByKey.TryGetValue(acctKey, out var account))
            {
                account = ServiceAccount.Create(
                    service.Id,
                    AccountIdentifier.Create(row.AccountIdentifier),
                    $"{service.Name} ({row.AccountIdentifier})",
                    row.IsSharedAccount);
                await dbContext.ServiceAccounts.AddAsync(account, ct);
                accountsByKey[acctKey] = account;
            }

            if (!string.IsNullOrWhiteSpace(row.EmployeeBusinessId)
                && employeeIdsByBusinessId.TryGetValue(row.EmployeeBusinessId, out var empId))
            {
                var assignKey = $"{account.Id:N}|{empId:N}";
                if (activeAssignKeys.Add(assignKey))
                {
                    var role = string.IsNullOrWhiteSpace(row.AccessRole) ? "Member" : row.AccessRole;
                    await dbContext.AccessAssignments.AddAsync(
                        AccessAssignment.Grant(service.Id, account.Id, empId, role, actorId, utcNow),
                        ct);
                }
            }

            provenance.Add(new CutoverProvenanceRecord(
                "ThirdPartyServices",
                row.RowNumber,
                Hash($"{row.ServiceBusinessId}|{row.AccountIdentifier}|{row.EmployeeBusinessId}"),
                nameof(ServiceAccount),
                $"{row.ServiceBusinessId}:{row.AccountIdentifier}"));
            valid++;
        }

        var existingSubs = await dbContext.Subscriptions.ToListAsync(ct);
        var subsByBid = existingSubs.ToDictionary(s => s.BusinessId.Value, StringComparer.OrdinalIgnoreCase);

        foreach (var row in observation.BillingSubscriptions)
        {
            source++;
            if (string.IsNullOrWhiteSpace(row.SubscriptionBusinessId) && string.IsNullOrWhiteSpace(row.ServiceBusinessId))
            {
                skipped++;
                continue;
            }
            if (string.IsNullOrWhiteSpace(row.SubscriptionBusinessId) || !servicesByBid.TryGetValue(row.ServiceBusinessId, out var service))
            {
                await dbContext.DataQualityExceptions.AddAsync(DataQualityException.Create(null, "CUTOVER_ORPHAN_SUBSCRIPTION", "Warning", "BillingMonitor", row.RowNumber, row.SubscriptionBusinessId, "ServiceBusinessId", $"Subscription '{row.SubscriptionBusinessId}' references unknown service '{row.ServiceBusinessId}'.", false), ct);
                quarantined++;
                continue;
            }

            var cycle = Enum.TryParse<BillingCycle>(row.Cycle, true, out var parsedCycle)
                ? parsedCycle
                : BillingCycle.Monthly;
            var amount = decimal.TryParse(row.ExpectedAmount, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsedAmt) && parsedAmt >= 0m
                ? parsedAmt
                : 0m;
            var currency = string.IsNullOrWhiteSpace(row.CurrencyCode) ? "PHP" : row.CurrencyCode.Trim().ToUpperInvariant();
            var plan = string.IsNullOrWhiteSpace(row.PlanName) ? "Standard" : row.PlanName.Trim();

            if (!subsByBid.TryGetValue(row.SubscriptionBusinessId, out var sub))
            {
                sub = Subscription.Create(
                    SubscriptionBusinessId.Create(row.SubscriptionBusinessId),
                    service.Id,
                    plan,
                    cycle,
                    amount,
                    currency);
                await dbContext.Subscriptions.AddAsync(sub, ct);
                subsByBid[sub.BusinessId.Value] = sub;
            }
            else
            {
                sub.UpdatePlanDetails(plan, cycle, amount, currency);
            }

            if (!string.IsNullOrWhiteSpace(row.VerifiedNextDueDate)
                && DateOnly.TryParse(row.VerifiedNextDueDate, CultureInfo.InvariantCulture, out var verifiedDue)
                && (sub.VerifiedNextDueDate != verifiedDue || sub.VerificationStatus != BillingVerificationStatus.Verified))
            {
                sub.UpdateVerifiedNextDue(
                    verifiedDue,
                    BillingVerificationStatus.Verified,
                    actorId,
                    "Verified from canonical BillingMonitor sheet during controlled cutover.",
                    utcNow);
            }

            provenance.Add(new CutoverProvenanceRecord(
                "BillingMonitor",
                row.RowNumber,
                Hash($"{row.SubscriptionBusinessId}|{row.ServiceBusinessId}|{plan}|{cycle}|{amount}"),
                nameof(Subscription),
                row.SubscriptionBusinessId));
            valid++;
        }

        return (source, valid, quarantined, skipped);
    }

    private static string Hash(string raw) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
}
