using EduQuest.Domain.Migration.Contracts;

namespace EduQuest.Infrastructure.GoogleSheets.Contracts;

public sealed record CanonicalSheetContractDefinition(
    string ContractKey,
    string DefaultTabName,
    string Version,
    IReadOnlyList<string> ExpectedHeaders,
    SchemaFingerprint ExpectedFingerprint,
    bool IsBlockedLegacy);

public static class SchemaContractRegistry
{
    public static IReadOnlyDictionary<string, CanonicalSheetContractDefinition> Definitions { get; } =
        BuildRegistry();

    private static IReadOnlyDictionary<string, CanonicalSheetContractDefinition> BuildRegistry()
    {
        var entries = new[]
        {
            Create("EmployeesV1", "Employees", "v1",
                ["EmployeeBusinessId", "FirstName", "MiddleName", "LastName", "Suffix", "WorkEmail", "DepartmentBusinessId", "JobTitle", "StartDate", "EndDate", "Status"], false),
            Create("DepartmentsV1", "Departments", "v1",
                ["DepartmentBusinessId", "Name", "Description", "ParentDepartmentBusinessId", "Status"], false),
            Create("ApplicationUsersV1", "LoginRegistry", "v1",
                ["UserBusinessId", "Email", "DisplayName", "LinkedEmployeeBusinessId", "DesiredEnabled"], false),
            Create("ThirdPartyCompactV2", "ThirdPartyServices", "v2",
                ["ServiceBusinessId", "ServiceName", "Category", "AccountIdentifier", "IsSharedAccount", "EmployeeBusinessId", "AccessRole"], false),
            Create("BillingMonitorV1", "BillingMonitor", "v1",
                ["SubscriptionBusinessId", "ServiceBusinessId", "PlanName", "Cycle", "ExpectedAmount", "CurrencyCode", "VerifiedNextDueDate"], false),
            Create("ThirdPartyLegacyV1", "LegacyThirdPartyV1", "v1",
                ["LegacySheetColumn"], true)
        };

        return entries.ToDictionary(e => e.ContractKey, StringComparer.OrdinalIgnoreCase);
    }

    private static CanonicalSheetContractDefinition Create(
        string key,
        string tab,
        string ver,
        string[] headers,
        bool isBlocked) =>
        new(key, tab, ver, headers, SchemaFingerprintCalculator.Compute(headers), isBlocked);
}
