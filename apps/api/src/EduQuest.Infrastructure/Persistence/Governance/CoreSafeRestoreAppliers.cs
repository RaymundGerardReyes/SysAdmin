using System.Text.Json;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Core.Departments;
using EduQuest.Domain.Core.Employees;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Governance;

public sealed class DepartmentSafeRestoreApplier(EduQuestDbContext dbContext) : ISafeRestoreTargetApplier
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly HashSet<string> Supported = new(StringComparer.OrdinalIgnoreCase) { nameof(Department.Name), nameof(Department.Description), nameof(Department.Status) };
    public string EntityType => nameof(Department);

    public async Task<LiveRecordSnapshot?> GetLiveSnapshotAsync(string entityId, CancellationToken ct)
    {
        if (!Guid.TryParse(entityId, out var id)) return null;
        var dept = await dbContext.Departments.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id, ct);
        if (dept is null) return null;

        var map = new Dictionary<string, object?>
        {
            ["Id"] = dept.Id,
            ["BusinessId"] = dept.BusinessId.Value,
            ["Name"] = dept.Name,
            ["Description"] = dept.Description,
            ["Status"] = dept.Status.ToString(),
            ["ParentDepartmentId"] = dept.ParentDepartmentId,
            ["RowVersion"] = dept.RowVersion
        };

        return new LiveRecordSnapshot(EntityType, dept.Id.ToString(), dept.RowVersion, JsonSerializer.Serialize(map, JsonOptions));
    }

    public async Task<bool> ApplyRestoredFieldsAsync(
        string entityId,
        long expectedRowVersion,
        IReadOnlyDictionary<string, string?> fieldValuesJson,
        CancellationToken ct)
    {
        if (!Guid.TryParse(entityId, out var id) || !SafeRestoreFieldGuard.AllSupported(fieldValuesJson, Supported)) return false;
        var dept = await dbContext.Departments.FirstOrDefaultAsync(d => d.Id == id, ct);
        if (dept is null) return false;

        dbContext.Entry(dept).Property(d => d.RowVersion).OriginalValue = expectedRowVersion;

        var name = dept.Name;
        var description = dept.Description;
        var status = dept.Status;

        if (fieldValuesJson.TryGetValue(nameof(Department.Name), out var nameJson) && !string.IsNullOrWhiteSpace(nameJson))
            name = JsonSerializer.Deserialize<string>(nameJson, JsonOptions) ?? name;

        if (fieldValuesJson.TryGetValue(nameof(Department.Description), out var descJson))
            description = string.IsNullOrWhiteSpace(descJson) ? null : JsonSerializer.Deserialize<string>(descJson, JsonOptions);

        if (fieldValuesJson.TryGetValue(nameof(Department.Status), out var statusJson) && !string.IsNullOrWhiteSpace(statusJson))
        {
            var parsed = JsonSerializer.Deserialize<string>(statusJson, JsonOptions);
            if (Enum.TryParse<DepartmentStatus>(parsed, ignoreCase: true, out var statusVal))
                status = statusVal;
        }

        dept.UpdateDetails(name, description, status, dept.ParentDepartmentId);
        return true;
    }
}

public sealed class EmployeeSafeRestoreApplier(EduQuestDbContext dbContext) : ISafeRestoreTargetApplier
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly HashSet<string> Supported = new(StringComparer.OrdinalIgnoreCase) { nameof(Employee.JobTitle), "Name.FirstName", "Name.MiddleName", "Name.LastName", "Name.Suffix" };
    public string EntityType => nameof(Employee);

    public async Task<LiveRecordSnapshot?> GetLiveSnapshotAsync(string entityId, CancellationToken ct)
    {
        if (!Guid.TryParse(entityId, out var id)) return null;
        var emp = await dbContext.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id, ct);
        if (emp is null) return null;

        var map = new Dictionary<string, object?>
        {
            ["Id"] = emp.Id,
            ["BusinessId"] = emp.BusinessId.Value,
            ["Name.FirstName"] = emp.Name.FirstName,
            ["Name.MiddleName"] = emp.Name.MiddleName,
            ["Name.LastName"] = emp.Name.LastName,
            ["Name.Suffix"] = emp.Name.Suffix,
            ["JobTitle"] = emp.JobTitle,
            ["DepartmentId"] = emp.DepartmentId,
            ["Status"] = emp.Status.ToString(),
            ["RowVersion"] = emp.RowVersion
        };

        return new LiveRecordSnapshot(EntityType, emp.Id.ToString(), emp.RowVersion, JsonSerializer.Serialize(map, JsonOptions));
    }

    public async Task<bool> ApplyRestoredFieldsAsync(
        string entityId,
        long expectedRowVersion,
        IReadOnlyDictionary<string, string?> fieldValuesJson,
        CancellationToken ct)
    {
        if (!Guid.TryParse(entityId, out var id) || !SafeRestoreFieldGuard.AllSupported(fieldValuesJson, Supported)) return false;
        var emp = await dbContext.Employees.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (emp is null) return false;

        dbContext.Entry(emp).Property(e => e.RowVersion).OriginalValue = expectedRowVersion;

        string? restoredJobTitle = null;
        if (fieldValuesJson.TryGetValue(nameof(Employee.JobTitle), out var titleJson) && !string.IsNullOrWhiteSpace(titleJson))
            restoredJobTitle = JsonSerializer.Deserialize<string>(titleJson, JsonOptions);

        var first = emp.Name.FirstName;
        var middle = emp.Name.MiddleName;
        var last = emp.Name.LastName;
        var suffix = emp.Name.Suffix;
        var nameChanged = false;

        if (fieldValuesJson.TryGetValue("Name.FirstName", out var fJson) && !string.IsNullOrWhiteSpace(fJson))
        { first = JsonSerializer.Deserialize<string>(fJson, JsonOptions) ?? first; nameChanged = true; }
        if (fieldValuesJson.TryGetValue("Name.MiddleName", out var mJson))
        { middle = string.IsNullOrWhiteSpace(mJson) ? null : JsonSerializer.Deserialize<string>(mJson, JsonOptions); nameChanged = true; }
        if (fieldValuesJson.TryGetValue("Name.LastName", out var lJson) && !string.IsNullOrWhiteSpace(lJson))
        { last = JsonSerializer.Deserialize<string>(lJson, JsonOptions) ?? last; nameChanged = true; }
        if (fieldValuesJson.TryGetValue("Name.Suffix", out var sJson))
        { suffix = string.IsNullOrWhiteSpace(sJson) ? null : JsonSerializer.Deserialize<string>(sJson, JsonOptions); nameChanged = true; }

        emp.RestoreProfileFields(nameChanged ? PersonName.Create(first, middle, last, suffix) : null, restoredJobTitle);
        return true;
    }
}
