using EduQuest.Application.Abstractions.Billing;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.ZohoExpense;

public sealed class ZohoExpenseOptions
{
    public const string SectionName = "Integrations:ZohoExpense";

    public bool Enabled { get; set; }
    public string BaseUrl { get; set; } = string.Empty;
    public string OrganizationId { get; set; } = string.Empty;

    /// <summary>Zoho needs IDs, not names. Key: the name shown in EduQuest.</summary>
    public Dictionary<string, string> CategoryIds { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> CurrencyIds { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public int SweepIntervalSeconds { get; set; } = 900;
    public int RetryDelaySeconds { get; set; } = 300;
    public int LeaseSeconds { get; set; } = 300;
    public int RequestTimeoutSeconds { get; set; } = 30;
    public int MaxAttempts { get; set; } = 5;
}

/// <summary>
/// Until a real key is supported, only an address on this computer is accepted. It must be impossible
/// to reach the real Zoho by a configuration mistake.
/// </summary>
public sealed class ZohoExpenseOptionsValidator : IValidateOptions<ZohoExpenseOptions>
{
    public ValidateOptionsResult Validate(string? name, ZohoExpenseOptions options)
    {
        if (!options.Enabled) return ValidateOptionsResult.Success;

        if (!Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var uri) ||
            uri.Scheme is not ("http" or "https") || !uri.IsLoopback)
        {
            return ValidateOptionsResult.Fail("Zoho Expense can only use an address on this computer until a real key is supported.");
        }

        if (string.IsNullOrWhiteSpace(options.OrganizationId))
            return ValidateOptionsResult.Fail("Zoho Expense needs an organization ID.");

        return options.SweepIntervalSeconds < 1 || options.RetryDelaySeconds < 0 || options.MaxAttempts < 1 ||
            options.RequestTimeoutSeconds < 1 || options.LeaseSeconds <= options.RequestTimeoutSeconds * 3
            ? ValidateOptionsResult.Fail("Zoho Expense timing settings are not valid. The lease must outlast three requests.")
            : ValidateOptionsResult.Success;
    }
}

public sealed class ZohoPurchaseRequestAutomation(IOptions<ZohoExpenseOptions> options) : IPurchaseRequestAutomation
{
    public bool IsEnabled => options.Value.Enabled;
}
