using System.Text.Json;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Access.Services;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Identity.Users;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Governance;

public sealed class ServiceSafeRestoreApplier(EduQuestDbContext dbContext) : ISafeRestoreTargetApplier
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly HashSet<string> Supported = new(StringComparer.OrdinalIgnoreCase) { nameof(Service.Name), nameof(Service.Category), nameof(Service.ProviderVendor), nameof(Service.PortalUrl), nameof(Service.Status), nameof(Service.Notes) };
    public string EntityType => nameof(Service);

    public async Task<LiveRecordSnapshot?> GetLiveSnapshotAsync(string entityId, CancellationToken ct)
    {
        if (!Guid.TryParse(entityId, out var id)) return null;
        var svc = await dbContext.Services.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, ct);
        if (svc is null) return null;

        var map = new Dictionary<string, object?>
        {
            ["Id"] = svc.Id,
            ["BusinessId"] = svc.BusinessId.Value,
            ["Name"] = svc.Name,
            ["Category"] = svc.Category,
            ["ProviderVendor"] = svc.ProviderVendor,
            ["PortalUrl"] = svc.PortalUrl,
            ["Status"] = svc.Status.ToString(),
            ["Notes"] = svc.Notes,
            ["RowVersion"] = svc.RowVersion
        };

        return new LiveRecordSnapshot(EntityType, svc.Id.ToString(), svc.RowVersion, JsonSerializer.Serialize(map, JsonOptions));
    }

    public async Task<bool> ApplyRestoredFieldsAsync(
        string entityId,
        long expectedRowVersion,
        IReadOnlyDictionary<string, string?> fieldValuesJson,
        CancellationToken ct)
    {
        if (!Guid.TryParse(entityId, out var id) || !SafeRestoreFieldGuard.AllSupported(fieldValuesJson, Supported)) return false;
        var svc = await dbContext.Services.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (svc is null) return false;

        dbContext.Entry(svc).Property(s => s.RowVersion).OriginalValue = expectedRowVersion;

        var name = fieldValuesJson.TryGetValue(nameof(Service.Name), out var nameJson) && !string.IsNullOrWhiteSpace(nameJson)
            ? JsonSerializer.Deserialize<string>(nameJson, JsonOptions) ?? svc.Name
            : svc.Name;
        var category = fieldValuesJson.TryGetValue(nameof(Service.Category), out var catJson) && !string.IsNullOrWhiteSpace(catJson)
            ? JsonSerializer.Deserialize<string>(catJson, JsonOptions) ?? svc.Category
            : svc.Category;
        var vendor = fieldValuesJson.TryGetValue(nameof(Service.ProviderVendor), out var vendorJson)
            ? (string.IsNullOrWhiteSpace(vendorJson) ? null : JsonSerializer.Deserialize<string>(vendorJson, JsonOptions))
            : svc.ProviderVendor;
        var portalUrl = fieldValuesJson.TryGetValue(nameof(Service.PortalUrl), out var urlJson)
            ? (string.IsNullOrWhiteSpace(urlJson) ? null : JsonSerializer.Deserialize<string>(urlJson, JsonOptions))
            : svc.PortalUrl;
        var notes = fieldValuesJson.TryGetValue(nameof(Service.Notes), out var notesJson)
            ? (string.IsNullOrWhiteSpace(notesJson) ? null : JsonSerializer.Deserialize<string>(notesJson, JsonOptions))
            : svc.Notes;
        var status = svc.Status;
        if (fieldValuesJson.TryGetValue(nameof(Service.Status), out var statusJson) && !string.IsNullOrWhiteSpace(statusJson))
        {
            var parsed = JsonSerializer.Deserialize<string>(statusJson, JsonOptions);
            if (Enum.TryParse<ServiceStatus>(parsed, ignoreCase: true, out var statusVal))
                status = statusVal;
        }

        svc.UpdateDetails(name, category, vendor, portalUrl, status, notes);
        return true;
    }
}

public sealed class ServiceAccountSafeRestoreApplier(EduQuestDbContext dbContext) : ISafeRestoreTargetApplier
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly HashSet<string> Supported = new(StringComparer.OrdinalIgnoreCase) { nameof(ServiceAccount.DisplayLabel), nameof(ServiceAccount.IsSharedAccount), nameof(ServiceAccount.CredentialVaultRef) };
    public string EntityType => nameof(ServiceAccount);

    public async Task<LiveRecordSnapshot?> GetLiveSnapshotAsync(string entityId, CancellationToken ct)
    {
        if (!Guid.TryParse(entityId, out var id)) return null;
        var acc = await dbContext.ServiceAccounts.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id, ct);
        if (acc is null) return null;

        var map = new Dictionary<string, object?>
        {
            ["Id"] = acc.Id,
            ["ServiceId"] = acc.ServiceId,
            ["AccountIdentifier"] = acc.AccountIdentifier.Value,
            ["DisplayLabel"] = acc.DisplayLabel,
            ["IsSharedAccount"] = acc.IsSharedAccount,
            ["CredentialVaultRef"] = acc.CredentialVaultRef?.ReferenceUri,
            ["RowVersion"] = acc.RowVersion
        };

        return new LiveRecordSnapshot(EntityType, acc.Id.ToString(), acc.RowVersion, JsonSerializer.Serialize(map, JsonOptions));
    }

    public async Task<bool> ApplyRestoredFieldsAsync(
        string entityId,
        long expectedRowVersion,
        IReadOnlyDictionary<string, string?> fieldValuesJson,
        CancellationToken ct)
    {
        if (!Guid.TryParse(entityId, out var id) || !SafeRestoreFieldGuard.AllSupported(fieldValuesJson, Supported)) return false;
        var acc = await dbContext.ServiceAccounts.FirstOrDefaultAsync(a => a.Id == id, ct);
        if (acc is null) return false;

        dbContext.Entry(acc).Property(a => a.RowVersion).OriginalValue = expectedRowVersion;

        var label = fieldValuesJson.TryGetValue(nameof(ServiceAccount.DisplayLabel), out var lblJson) && !string.IsNullOrWhiteSpace(lblJson)
            ? JsonSerializer.Deserialize<string>(lblJson, JsonOptions) ?? acc.DisplayLabel
            : acc.DisplayLabel;
        var isShared = fieldValuesJson.TryGetValue(nameof(ServiceAccount.IsSharedAccount), out var sharedJson) && !string.IsNullOrWhiteSpace(sharedJson)
            ? JsonSerializer.Deserialize<bool>(sharedJson, JsonOptions)
            : acc.IsSharedAccount;
        var vaultRef = acc.CredentialVaultRef;
        if (fieldValuesJson.TryGetValue(nameof(ServiceAccount.CredentialVaultRef), out var refJson))
        {
            var raw = string.IsNullOrWhiteSpace(refJson) ? null : JsonSerializer.Deserialize<string>(refJson, JsonOptions);
            vaultRef = string.IsNullOrWhiteSpace(raw) ? null : CredentialVaultReference.Create(raw);
        }

        acc.RestoreDetails(label, isShared, vaultRef);
        return true;
    }
}

public sealed class SubscriptionSafeRestoreApplier(EduQuestDbContext dbContext) : ISafeRestoreTargetApplier
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly HashSet<string> Supported = new(StringComparer.OrdinalIgnoreCase) { nameof(Subscription.PlanName), nameof(Subscription.Cycle), nameof(Subscription.ExpectedAmount), nameof(Subscription.CurrencyCode), nameof(Subscription.Status) };
    public string EntityType => nameof(Subscription);

    public async Task<LiveRecordSnapshot?> GetLiveSnapshotAsync(string entityId, CancellationToken ct)
    {
        if (!Guid.TryParse(entityId, out var id)) return null;
        var sub = await dbContext.Subscriptions.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, ct);
        if (sub is null) return null;

        var map = new Dictionary<string, object?>
        {
            ["Id"] = sub.Id,
            ["BusinessId"] = sub.BusinessId.Value,
            ["PlanName"] = sub.PlanName,
            ["Cycle"] = sub.Cycle.ToString(),
            ["ExpectedAmount"] = sub.ExpectedAmount,
            ["CurrencyCode"] = sub.CurrencyCode,
            ["Status"] = sub.Status.ToString(),
            ["RowVersion"] = sub.RowVersion
        };

        return new LiveRecordSnapshot(EntityType, sub.Id.ToString(), sub.RowVersion, JsonSerializer.Serialize(map, JsonOptions));
    }

    public async Task<bool> ApplyRestoredFieldsAsync(
        string entityId,
        long expectedRowVersion,
        IReadOnlyDictionary<string, string?> fieldValuesJson,
        CancellationToken ct)
    {
        if (!Guid.TryParse(entityId, out var id) || !SafeRestoreFieldGuard.AllSupported(fieldValuesJson, Supported)) return false;
        var sub = await dbContext.Subscriptions.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (sub is null) return false;

        dbContext.Entry(sub).Property(s => s.RowVersion).OriginalValue = expectedRowVersion;

        var planName = fieldValuesJson.TryGetValue(nameof(Subscription.PlanName), out var planJson) && !string.IsNullOrWhiteSpace(planJson)
            ? JsonSerializer.Deserialize<string>(planJson, JsonOptions) ?? sub.PlanName
            : sub.PlanName;
        var cycle = sub.Cycle;
        if (fieldValuesJson.TryGetValue(nameof(Subscription.Cycle), out var cycleJson) && !string.IsNullOrWhiteSpace(cycleJson))
        {
            var parsed = JsonSerializer.Deserialize<string>(cycleJson, JsonOptions);
            if (Enum.TryParse<BillingCycle>(parsed, ignoreCase: true, out var cycleVal))
                cycle = cycleVal;
        }
        var amount = fieldValuesJson.TryGetValue(nameof(Subscription.ExpectedAmount), out var amtJson) && !string.IsNullOrWhiteSpace(amtJson)
            ? JsonSerializer.Deserialize<decimal>(amtJson, JsonOptions)
            : sub.ExpectedAmount;
        var currency = fieldValuesJson.TryGetValue(nameof(Subscription.CurrencyCode), out var curJson) && !string.IsNullOrWhiteSpace(curJson)
            ? JsonSerializer.Deserialize<string>(curJson, JsonOptions) ?? sub.CurrencyCode
            : sub.CurrencyCode;
        var status = sub.Status;
        if (fieldValuesJson.TryGetValue(nameof(Subscription.Status), out var statusJson) && !string.IsNullOrWhiteSpace(statusJson))
        {
            var parsed = JsonSerializer.Deserialize<string>(statusJson, JsonOptions);
            if (Enum.TryParse<SubscriptionStatus>(parsed, ignoreCase: true, out var statusVal))
                status = statusVal;
        }

        sub.RestorePlanDetails(planName, cycle, amount, currency, status);
        return true;
    }
}
