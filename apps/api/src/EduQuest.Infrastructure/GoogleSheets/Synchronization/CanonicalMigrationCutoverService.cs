using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Domain.Common;
using EduQuest.Domain.Core.Departments;
using EduQuest.Domain.Core.Employees;
using EduQuest.Domain.Identity.Users;
using EduQuest.Domain.Migration.Quality;
using EduQuest.Infrastructure.GoogleSheets.Adapters;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.GoogleSheets.Synchronization;

public sealed class CanonicalMigrationCutoverService(
    IReadOnlySheetGateway sheetGateway,
    EduQuestDbContext dbContext,
    TimeProvider timeProvider)
    : ICanonicalMigrationCutoverService
{
    public async Task<PrefetchedWorkbookSnapshot> FetchAndHashSnapshotAsync(
        string spreadsheetId,
        CancellationToken ct)
    {
        var tabs = await sheetGateway.ReadWorkbookTabsAsync(spreadsheetId.Trim(), null, ct);
        return new PrefetchedWorkbookSnapshot(spreadsheetId.Trim(), ComputeManifestHash(tabs), tabs, timeProvider.GetUtcNow());
    }

    public async Task<Result<ControlledCutoverUpsertStats>> ApplyIdempotentUpsertsAsync(
        PrefetchedWorkbookSnapshot snapshot,
        string actorId,
        DateTimeOffset utcNow,
        CancellationToken ct)
    {
        var observation = CanonicalObservationAssembler.Assemble(snapshot.Tabs);
        var provenance = new List<CutoverProvenanceRecord>();
        int source = 0, valid = 0, quarantined = 0, skipped = 0;

        // 1. Departments (two-pass so parent-after-child rows resolve cleanly)
        var deptByBid = (await dbContext.Departments.ToListAsync(ct))
            .ToDictionary(d => d.BusinessId.Value, StringComparer.OrdinalIgnoreCase);
        var pendingParentLinks = new List<(Department Dept, CanonicalDepartmentSheetRow Row, DepartmentStatus Status)>();

        foreach (var row in observation.Departments)
        {
            source++;
            if (string.IsNullOrWhiteSpace(row.DepartmentBusinessId) || string.IsNullOrWhiteSpace(row.Name))
            {
                skipped++;
                continue;
            }

            var status = Enum.TryParse<DepartmentStatus>(row.Status, true, out var parsedStatus) ? parsedStatus : DepartmentStatus.Active;
            Guid? parentId = !string.IsNullOrWhiteSpace(row.ParentDepartmentBusinessId)
                && deptByBid.TryGetValue(row.ParentDepartmentBusinessId, out var parent) ? parent.Id : null;

            if (!deptByBid.TryGetValue(row.DepartmentBusinessId, out var dept))
            {
                dept = Department.Create(DepartmentBusinessId.Create(row.DepartmentBusinessId), row.Name, row.Description, parentId, utcNow);
                if (status != DepartmentStatus.Active) dept.UpdateDetails(row.Name, row.Description, status, parentId);
                await dbContext.Departments.AddAsync(dept, ct);
                deptByBid[dept.BusinessId.Value] = dept;
            }
            else
            {
                dept.UpdateDetails(row.Name, row.Description, status, parentId);
            }

            if (parentId is null && !string.IsNullOrWhiteSpace(row.ParentDepartmentBusinessId))
                pendingParentLinks.Add((dept, row, status));

            provenance.Add(new CutoverProvenanceRecord(
                "Departments", row.RowNumber, Hash($"{row.DepartmentBusinessId}|{row.Name}"), nameof(Department), row.DepartmentBusinessId));
            valid++;
        }

        foreach (var (dept, row, status) in pendingParentLinks)
        {
            if (deptByBid.TryGetValue(row.ParentDepartmentBusinessId!, out var parent) && parent.Id != dept.Id)
                dept.UpdateDetails(row.Name, row.Description, status, parent.Id);
        }

        // 2. Employees (honoring sheet EmploymentStatus on both create and update)
        var empByBid = (await dbContext.Employees.ToListAsync(ct))
            .ToDictionary(e => e.BusinessId.Value, StringComparer.OrdinalIgnoreCase);

        foreach (var row in observation.Employees)
        {
            source++;
            if (string.IsNullOrWhiteSpace(row.EmployeeBusinessId) && string.IsNullOrWhiteSpace(row.WorkEmail))
            {
                skipped++;
                continue;
            }
            if (string.IsNullOrWhiteSpace(row.EmployeeBusinessId) || string.IsNullOrWhiteSpace(row.WorkEmail) || !deptByBid.TryGetValue(row.DepartmentBusinessId, out var dept))
            {
                await dbContext.DataQualityExceptions.AddAsync(DataQualityException.Create(null, "CUTOVER_ORPHAN_EMPLOYEE", "Warning", "Employees", row.RowNumber, row.EmployeeBusinessId, "DepartmentBusinessId", $"Employee '{row.EmployeeBusinessId}' missing email or active department '{row.DepartmentBusinessId}'.", false), ct);
                quarantined++;
                continue;
            }

            var personName = PersonName.Create(row.FirstName, row.MiddleName, row.LastName, row.Suffix);
            var email = EmailAddress.Create(row.WorkEmail);
            var startDate = DateOnly.TryParse(row.StartDate, CultureInfo.InvariantCulture, out var sd) ? sd : DateOnly.FromDateTime(utcNow.UtcDateTime);
            DateOnly? endDate = DateOnly.TryParse(row.EndDate, CultureInfo.InvariantCulture, out var ed) ? ed : null;
            var jobTitle = string.IsNullOrWhiteSpace(row.JobTitle) ? "Staff" : row.JobTitle;
            var empStatus = Enum.TryParse<EmploymentStatus>(row.Status, true, out var parsedEmpStatus) ? parsedEmpStatus : EmploymentStatus.Active;

            if (!empByBid.TryGetValue(row.EmployeeBusinessId, out var emp))
            {
                emp = Employee.Create(EmployeeBusinessId.Create(row.EmployeeBusinessId), personName, email, dept.Id, jobTitle, startDate, endDate, empStatus);
                await dbContext.Employees.AddAsync(emp, ct);
                empByBid[emp.BusinessId.Value] = emp;
            }
            else
            {
                emp.UpdateProfile(personName, email, jobTitle);
                if (emp.DepartmentId != dept.Id) emp.UpdateDepartment(dept.Id);
                if (emp.Status != empStatus || emp.EndDate != endDate)
                    emp.UpdateStatus(empStatus, endDate, "Synchronized via controlled migration cutover.", utcNow);
            }

            provenance.Add(new CutoverProvenanceRecord(
                "Employees", row.RowNumber, Hash($"{row.EmployeeBusinessId}|{row.WorkEmail}"), nameof(Employee), row.EmployeeBusinessId));
            valid++;
        }

        // 3. ApplicationUsers (bound-email protection + OnLeave standing parity)
        var userByBid = (await dbContext.ApplicationUsers.Include(u => u.GoogleIdentity).ToListAsync(ct))
            .ToDictionary(u => u.BusinessId.Value, StringComparer.OrdinalIgnoreCase);

        foreach (var row in observation.ApplicationUsers)
        {
            source++;
            if (string.IsNullOrWhiteSpace(row.UserBusinessId) || string.IsNullOrWhiteSpace(row.Email))
            {
                skipped++;
                continue;
            }

            Employee? linkedEmp = null;
            Guid? linkedEmpId = !string.IsNullOrWhiteSpace(row.LinkedEmployeeBusinessId)
                && empByBid.TryGetValue(row.LinkedEmployeeBusinessId, out linkedEmp) ? linkedEmp.Id : null;

            var standing = linkedEmp is null
                ? LinkedEmploymentStanding.NotLinked
                : linkedEmp.Status == EmploymentStatus.OnLeave
                    ? LinkedEmploymentStanding.OnLeave
                    : linkedEmp.IsCurrentlyEmployed ? LinkedEmploymentStanding.Active : LinkedEmploymentStanding.Terminated;

            var desired = row.DesiredEnabled ? RegistryDesiredStatus.Enabled : RegistryDesiredStatus.Disabled;

            if (!userByBid.TryGetValue(row.UserBusinessId, out var user))
            {
                user = ApplicationUser.Create(
                    UserBusinessId.Create(row.UserBusinessId), row.Email,
                    string.IsNullOrWhiteSpace(row.DisplayName) ? row.Email : row.DisplayName, linkedEmpId);
                if (standing != user.EmploymentStanding)
                    user.UpdateProfile(user.DisplayName, linkedEmpId, standing, user.CredentialVaultRef);
                user.UpdateRegistryDesiredStatus(desired);
                await dbContext.ApplicationUsers.AddAsync(user, ct);
                userByBid[user.BusinessId.Value] = user;
            }
            else
            {
                if (user.GoogleIdentity is not null
                    && !string.Equals(user.NormalizedEmail, row.Email.Trim().ToLowerInvariant(), StringComparison.OrdinalIgnoreCase))
                {
                    return Error.Conflict(
                        "MIGRATION_BOUND_EMAIL_MISMATCH",
                        $"Cannot mutate email for Google-bound user '{row.UserBusinessId}'. Use administrative Google rebind instead.");
                }

                user.UpdateProfile(
                    string.IsNullOrWhiteSpace(row.DisplayName) ? user.DisplayName : row.DisplayName,
                    linkedEmpId, standing, user.CredentialVaultRef);
                user.UpdateRegistryDesiredStatus(desired);
            }

            provenance.Add(new CutoverProvenanceRecord(
                "LoginRegistry", row.RowNumber, Hash($"{row.UserBusinessId}|{row.Email}|{desired}"), nameof(ApplicationUser), row.UserBusinessId));
            valid++;
        }

        // 4 & 5. Services / ServiceAccounts / AccessAssignments & Subscriptions
        var empIdsByBid = empByBid.ToDictionary(kv => kv.Key, kv => kv.Value.Id, StringComparer.OrdinalIgnoreCase);
        var abApplier = new CanonicalAccessBillingCutoverApplier(dbContext);
        var (abSource, abValid, abQuarantined, abSkipped) = await abApplier.ApplyAsync(observation, empIdsByBid, actorId, utcNow, provenance, ct);

        return new ControlledCutoverUpsertStats(source + abSource, valid + abValid, quarantined + abQuarantined, skipped + abSkipped, provenance);
    }

    private static string ComputeManifestHash(IReadOnlyList<RawSheetTabPayload> tabs)
    {
        var sb = new StringBuilder();
        foreach (var tab in tabs.OrderBy(t => t.TabName, StringComparer.OrdinalIgnoreCase))
        {
            sb.Append(tab.TabName).Append('|').Append(string.Join(",", tab.Headers)).Append('\n');
            foreach (var row in tab.Rows) sb.Append(string.Join("\t", row)).Append('\n');
        }
        return "sha256-" + Hash(sb.ToString());
    }

    private static string Hash(string raw) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
}
