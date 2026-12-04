using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Domain.Common;
using EduQuest.Domain.Core.Departments;
using EduQuest.Domain.Core.Employees;
using EduQuest.Domain.Identity.Users;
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
        var hash = ComputeManifestHash(tabs);
        return new PrefetchedWorkbookSnapshot(
            spreadsheetId.Trim(),
            hash,
            tabs,
            timeProvider.GetUtcNow());
    }

    public async Task<Result<ControlledCutoverUpsertStats>> ApplyIdempotentUpsertsAsync(
        PrefetchedWorkbookSnapshot snapshot,
        string actorId,
        DateTimeOffset utcNow,
        CancellationToken ct)
    {
        var observation = CanonicalObservationAssembler.Assemble(snapshot.Tabs);
        var provenance = new List<CutoverProvenanceRecord>();
        var source = 0;
        var valid = 0;
        var skipped = 0;

        // 1. Departments
        var departments = await dbContext.Departments.ToListAsync(ct);
        var deptByBid = departments.ToDictionary(d => d.BusinessId.Value, StringComparer.OrdinalIgnoreCase);

        foreach (var row in observation.Departments)
        {
            source++;
            if (string.IsNullOrWhiteSpace(row.DepartmentBusinessId) || string.IsNullOrWhiteSpace(row.Name))
            {
                skipped++;
                continue;
            }

            Guid? parentId = !string.IsNullOrWhiteSpace(row.ParentDepartmentBusinessId)
                && deptByBid.TryGetValue(row.ParentDepartmentBusinessId, out var parent)
                    ? parent.Id
                    : null;

            var status = Enum.TryParse<DepartmentStatus>(row.Status, true, out var parsedStatus)
                ? parsedStatus
                : DepartmentStatus.Active;

            if (!deptByBid.TryGetValue(row.DepartmentBusinessId, out var dept))
            {
                dept = Department.Create(
                    DepartmentBusinessId.Create(row.DepartmentBusinessId),
                    row.Name,
                    row.Description,
                    parentId,
                    utcNow);
                await dbContext.Departments.AddAsync(dept, ct);
                deptByBid[dept.BusinessId.Value] = dept;
            }
            else
            {
                dept.UpdateDetails(row.Name, row.Description, status, parentId);
            }

            provenance.Add(new CutoverProvenanceRecord(
                "Departments", row.RowNumber, Hash($"{row.DepartmentBusinessId}|{row.Name}"), nameof(Department), row.DepartmentBusinessId));
            valid++;
        }

        // 2. Employees
        var employees = await dbContext.Employees.ToListAsync(ct);
        var empByBid = employees.ToDictionary(e => e.BusinessId.Value, StringComparer.OrdinalIgnoreCase);

        foreach (var row in observation.Employees)
        {
            source++;
            if (string.IsNullOrWhiteSpace(row.EmployeeBusinessId)
                || string.IsNullOrWhiteSpace(row.WorkEmail)
                || !deptByBid.TryGetValue(row.DepartmentBusinessId, out var dept))
            {
                skipped++;
                continue;
            }

            var personName = PersonName.Create(row.FirstName, row.MiddleName, row.LastName, row.Suffix);
            var email = EmailAddress.Create(row.WorkEmail);
            var startDate = DateOnly.TryParse(row.StartDate, CultureInfo.InvariantCulture, out var sd)
                ? sd
                : DateOnly.FromDateTime(utcNow.UtcDateTime);
            DateOnly? endDate = DateOnly.TryParse(row.EndDate, CultureInfo.InvariantCulture, out var ed) ? ed : null;
            var jobTitle = string.IsNullOrWhiteSpace(row.JobTitle) ? "Staff" : row.JobTitle;

            if (!empByBid.TryGetValue(row.EmployeeBusinessId, out var emp))
            {
                emp = Employee.Create(
                    EmployeeBusinessId.Create(row.EmployeeBusinessId),
                    personName,
                    email,
                    dept.Id,
                    jobTitle,
                    startDate,
                    endDate);
                await dbContext.Employees.AddAsync(emp, ct);
                empByBid[emp.BusinessId.Value] = emp;
            }
            else
            {
                emp.UpdateProfile(personName, email, jobTitle);
                if (emp.DepartmentId != dept.Id)
                    emp.UpdateDepartment(dept.Id);
            }

            provenance.Add(new CutoverProvenanceRecord(
                "Employees", row.RowNumber, Hash($"{row.EmployeeBusinessId}|{row.WorkEmail}"), nameof(Employee), row.EmployeeBusinessId));
            valid++;
        }

        // 3. ApplicationUsers (with GoogleIdentity bound-email protection)
        var users = await dbContext.ApplicationUsers.Include(u => u.GoogleIdentity).ToListAsync(ct);
        var userByBid = users.ToDictionary(u => u.BusinessId.Value, StringComparer.OrdinalIgnoreCase);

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
                && empByBid.TryGetValue(row.LinkedEmployeeBusinessId, out linkedEmp)
                    ? linkedEmp.Id
                    : null;

            var standing = linkedEmp is null
                ? LinkedEmploymentStanding.NotLinked
                : linkedEmp.IsCurrentlyEmployed
                    ? LinkedEmploymentStanding.Active
                    : LinkedEmploymentStanding.Terminated;

            var desired = row.DesiredEnabled ? RegistryDesiredStatus.Enabled : RegistryDesiredStatus.Disabled;

            if (!userByBid.TryGetValue(row.UserBusinessId, out var user))
            {
                user = ApplicationUser.Create(
                    UserBusinessId.Create(row.UserBusinessId),
                    row.Email,
                    string.IsNullOrWhiteSpace(row.DisplayName) ? row.Email : row.DisplayName,
                    linkedEmpId);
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
                    linkedEmpId,
                    standing,
                    user.CredentialVaultRef);
                user.UpdateRegistryDesiredStatus(desired);
            }

            provenance.Add(new CutoverProvenanceRecord(
                "LoginRegistry", row.RowNumber, Hash($"{row.UserBusinessId}|{row.Email}|{desired}"), nameof(ApplicationUser), row.UserBusinessId));
            valid++;
        }

        // 4 & 5. Services / ServiceAccounts / AccessAssignments & Subscriptions
        var empIdsByBid = empByBid.ToDictionary(kv => kv.Key, kv => kv.Value.Id, StringComparer.OrdinalIgnoreCase);
        var abApplier = new CanonicalAccessBillingCutoverApplier(dbContext);
        var (abSource, abValid, abSkipped) = await abApplier.ApplyAsync(
            observation, empIdsByBid, actorId, utcNow, provenance, ct);

        return new ControlledCutoverUpsertStats(
            SourceRowCount: source + abSource,
            StagedValidCount: valid + abValid,
            QuarantinedExceptionCount: 0,
            SkippedEmptyCount: skipped + abSkipped,
            Provenance: provenance);
    }

    private static string ComputeManifestHash(IReadOnlyList<RawSheetTabPayload> tabs)
    {
        var sb = new StringBuilder();
        foreach (var tab in tabs.OrderBy(t => t.TabName, StringComparer.OrdinalIgnoreCase))
        {
            sb.Append(tab.TabName).Append('|').Append(string.Join(",", tab.Headers)).Append('\n');
            foreach (var row in tab.Rows)
                sb.Append(string.Join("\t", row)).Append('\n');
        }
        return "sha256-" + Hash(sb.ToString());
    }

    private static string Hash(string raw) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
}
