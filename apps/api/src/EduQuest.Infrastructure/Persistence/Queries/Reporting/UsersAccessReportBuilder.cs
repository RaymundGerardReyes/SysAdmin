using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Application.Features.Reporting.Exports;
using EduQuest.Domain.Identity.Users;
using Npgsql;

namespace EduQuest.Infrastructure.Persistence.Queries.Reporting;

internal sealed class UsersAccessReportBuilder(NpgsqlDataSource dataSource)
{
    private const int MaxRows = 25_000;

    private sealed record UserRow(
        Guid UserId,
        string BusinessId,
        string DisplayName,
        string Email,
        string DepartmentName,
        string StatusLabel,
        Guid? LinkedEmployeeId);

    private sealed record GrantRow(
        Guid EmployeeId,
        Guid ServiceId,
        string ServiceBusinessId,
        string ServiceName,
        string ServiceCategory,
        Guid ServiceAccountId,
        bool IsSharedAccount,
        string GrantedByActorId,
        DateTimeOffset GrantedAtUtc);

    public async Task<ReportDocument> BuildAsync(
        ReportExportRequest request,
        string actorId,
        DateTimeOffset utcNow,
        CancellationToken ct)
    {
        var users = await LoadUsersAsync(request.IncludeInactive, ct);
        var grants = await LoadGrantsAsync(request.IncludeVoided, ct);

        var grantsByEmp = grants.GroupBy(g => g.EmployeeId).ToDictionary(g => g.Key, g => g.ToList());
        var userDetailRows = new List<IReadOnlyList<object?>>(users.Count);
        var usersWithAccess = 0;

        foreach (var u in users)
        {
            var empGrants = u.LinkedEmployeeId.HasValue && grantsByEmp.TryGetValue(u.LinkedEmployeeId.Value, out var list)
                ? list
                : [];
            var distinctSystems = empGrants.Select(g => g.ServiceName).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n).ToList();
            var distinctAccounts = empGrants.Select(g => g.ServiceAccountId).Distinct().Count();
            DateTimeOffset? latestGrant = empGrants.Count > 0 ? empGrants.Max(g => g.GrantedAtUtc) : null;
            if (distinctSystems.Count > 0) usersWithAccess++;

            userDetailRows.Add([
                u.BusinessId, u.DisplayName, u.Email, u.DepartmentName, u.StatusLabel,
                distinctSystems.Count, distinctAccounts,
                distinctSystems.Count > 0 ? string.Join(", ", distinctSystems) : "None",
                latestGrant
            ]);
        }

        var systemRows = grants
            .GroupBy(g => (g.ServiceBusinessId, g.ServiceName, g.ServiceCategory))
            .OrderByDescending(g => g.Select(x => x.EmployeeId).Distinct().Count())
            .ThenBy(g => g.Key.ServiceName, StringComparer.OrdinalIgnoreCase)
            .Select(g => (IReadOnlyList<object?>)[
                g.Key.ServiceBusinessId,
                g.Key.ServiceName,
                g.Key.ServiceCategory,
                g.Select(x => x.EmployeeId).Distinct().Count(),
                g.Count(),
                g.Where(x => x.IsSharedAccount).Select(x => x.ServiceAccountId).Distinct().Count(),
                g.Where(x => !x.IsSharedAccount).Select(x => x.ServiceAccountId).Distinct().Count()
            ])
            .ToList();

        var grantorRows = grants
            .GroupBy(g => g.GrantedByActorId, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(g => g.Count())
            .ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .Select(g => (IReadOnlyList<object?>)[
                g.Key,
                g.Count(),
                g.Select(x => x.EmployeeId).Distinct().Count(),
                g.Select(x => x.ServiceId).Distinct().Count(),
                g.Max(x => x.GrantedAtUtc)
            ])
            .ToList();

        var activeUsers = users.Count(u => string.Equals(u.StatusLabel, nameof(ApplicationUserStatus.Active), StringComparison.OrdinalIgnoreCase));
        var kpis = new List<ReportKpiItem>
        {
            new("Total Users", users.Count.ToString(), $"{activeUsers} active"),
            new("Users With Access", usersWithAccess.ToString(), $"{users.Count - usersWithAccess} with 0 accesses"),
            new("Active Access Grants", grants.Count.ToString(), $"{systemRows.Count} system(s)"),
            new("Admins Providing Access", grantorRows.Count.ToString(), request.IncludeVoided ? "Includes removed" : "Active grants only")
        };

        var sections = new List<ReportTableSection>
        {
            new("Users & Access", "Application Users & System Access Coverage", [
                new("User ID"), new("Full Name"), new("Email"), new("Department"), new("Status"),
                new("Systems Count", ReportColumnKind.Integer), new("Accounts Count", ReportColumnKind.Integer),
                new("Systems Accessed"), new("Latest Grant (UTC)", ReportColumnKind.DateTimeUtc)
            ], userDetailRows),
            new("By System", "Access Count Breakdown by System", [
                new("Service ID"), new("System Name"), new("Category"),
                new("Users With Access", ReportColumnKind.Integer), new("Total Grants", ReportColumnKind.Integer),
                new("Shared Accounts", ReportColumnKind.Integer), new("Dedicated Accounts", ReportColumnKind.Integer)
            ], systemRows),
            new("Provided By", "Access Grants Provided by Administrator", [
                new("Provided By (Actor)"), new("Access Grants Provided", ReportColumnKind.Integer),
                new("Distinct Employees", ReportColumnKind.Integer), new("Distinct Systems", ReportColumnKind.Integer),
                new("Latest Grant (UTC)", ReportColumnKind.DateTimeUtc)
            ], grantorRows)
        };

        return new ReportDocument(
            ReportCatalogKeys.UsersAccessSummary,
            "Users & System Access Coverage Report",
            request.IncludeInactive ? "All application users (including inactive)" : "Active application users & provisioned systems",
            utcNow.ToString("yyyy-MM-dd"),
            actorId,
            utcNow,
            kpis,
            sections,
            userDetailRows.Count);
    }

    private async Task<List<UserRow>> LoadUsersAsync(bool includeInactive, CancellationToken ct)
    {
        const string sql = """
            SELECT u.id, u.user_business_id, u.display_name, u.normalized_email,
                   coalesce(d.name, 'Unassigned') AS department_name, u.status, u.linked_employee_id
            FROM identity.application_users u
            LEFT JOIN core.employees e ON e.id = u.linked_employee_id
            LEFT JOIN core.departments d ON d.id = e.department_id
            WHERE (@includeInactive = true OR u.status = @activeStatus)
            ORDER BY u.display_name ASC, u.user_business_id ASC
            LIMIT @limit;
            """;
        var rows = new List<UserRow>();
        await using var cmd = dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("includeInactive", includeInactive);
        cmd.Parameters.AddWithValue("activeStatus", (int)ApplicationUserStatus.Active);
        cmd.Parameters.AddWithValue("limit", MaxRows);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            var statusLabel = ((ApplicationUserStatus)r.GetInt32(5)).ToString();
            rows.Add(new UserRow(
                r.GetGuid(0), r.GetString(1), r.GetString(2), r.GetString(3),
                r.GetString(4), statusLabel, r.IsDBNull(6) ? null : r.GetGuid(6)));
        }
        return rows;
    }

    private async Task<List<GrantRow>> LoadGrantsAsync(bool includeRemoved, CancellationToken ct)
    {
        const string sql = """
            SELECT a.employee_id, s.id, s.service_business_id, s.name, s.category,
                   a.service_account_id, sa.is_shared_account, a.granted_by_actor_id, a.granted_at_utc
            FROM access.access_assignments a
            INNER JOIN access.services s ON s.id = a.service_id
            INNER JOIN access.service_accounts sa ON sa.id = a.service_account_id
            WHERE (@includeRemoved = true OR a.status <> 3)
            ORDER BY a.granted_at_utc DESC
            LIMIT @limit;
            """;
        var rows = new List<GrantRow>();
        await using var cmd = dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("includeRemoved", includeRemoved);
        cmd.Parameters.AddWithValue("limit", MaxRows);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            rows.Add(new GrantRow(
                r.GetGuid(0), r.GetGuid(1), r.GetString(2), r.GetString(3), r.GetString(4),
                r.GetGuid(5), r.GetBoolean(6), r.GetString(7), r.GetFieldValue<DateTimeOffset>(8)));
        }
        return rows;
    }
}
