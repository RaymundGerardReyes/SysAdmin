using EduQuest.Application.Abstractions.Sheets;

namespace EduQuest.Infrastructure.GoogleSheets.Adapters;

public sealed record CanonicalWorkbookObservation(
    IReadOnlyList<CanonicalDepartmentSheetRow> Departments,
    IReadOnlyList<CanonicalEmployeeSheetRow> Employees,
    IReadOnlyList<CanonicalApplicationUserSheetRow> ApplicationUsers,
    IReadOnlyList<CanonicalThirdPartyAccessSheetRow> ThirdPartyAccess,
    IReadOnlyList<CanonicalBillingMonitorSheetRow> BillingSubscriptions);

public static class CanonicalObservationAssembler
{
    public static CanonicalWorkbookObservation Assemble(IReadOnlyList<RawSheetTabPayload> tabs)
    {
        var byTab = tabs.ToDictionary(t => t.TabName, StringComparer.OrdinalIgnoreCase);

        return new CanonicalWorkbookObservation(
            Departments: byTab.TryGetValue("Departments", out var d) ? DepartmentsV1SheetAdapter.ParseRows(d.Rows) : [],
            Employees: byTab.TryGetValue("Employees", out var e) ? EmployeesV1SheetAdapter.ParseRows(e.Rows) : [],
            ApplicationUsers: byTab.TryGetValue("LoginRegistry", out var u) ? ApplicationUsersV1SheetAdapter.ParseRows(u.Rows) : [],
            ThirdPartyAccess: byTab.TryGetValue("ThirdPartyServices", out var a) ? ThirdPartyCompactV2SheetAdapter.ParseRows(a.Rows) : [],
            BillingSubscriptions: byTab.TryGetValue("BillingMonitor", out var b) ? BillingMonitorV1SheetAdapter.ParseRows(b.Rows) : []);
    }
}
