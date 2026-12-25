using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Reporting.CrmIntelligence;

/// <summary>
/// Enriches discovered CRM Task Owners / Done By names with matched EduQuest Employee profiles,
/// verified work emails, departments, and Google Chat DM readiness.
/// </summary>
public sealed class CrmDirectoryMatcher(EduQuestDbContext? dbContext = null)
{
    public async Task<IReadOnlyList<CrmDiscoveredActorDto>> EnrichActorsAsync(
        IReadOnlyList<CrmDiscoveredActorDto> rawActors,
        CancellationToken ct)
    {
        if (dbContext is null || rawActors.Count == 0) return rawActors;

        var employees = await (
            from e in dbContext.Employees.AsNoTracking()
            join d in dbContext.Departments.AsNoTracking() on e.DepartmentId equals d.Id into deptJoin
            from dept in deptJoin.DefaultIfEmpty()
            select new
            {
                e.Id,
                BusinessId = e.BusinessId.Value,
                FullName = e.Name.DerivedFullName,
                Email = e.WorkEmail.Value,
                DepartmentName = dept != null ? dept.Name : null
            }).ToListAsync(ct);

        var chatEmployeeIds = (await dbContext.EmployeeChatIdentities
            .AsNoTracking()
            .Select(c => c.EmployeeId)
            .ToListAsync(ct))
            .ToHashSet();

        var byFullName = new Dictionary<string, (Guid Id, string BusinessId, string Email, string? Dept)>(StringComparer.OrdinalIgnoreCase);
        var byEmail = new Dictionary<string, (Guid Id, string BusinessId, string Email, string? Dept)>(StringComparer.OrdinalIgnoreCase);

        foreach (var emp in employees)
        {
            var entry = (emp.Id, emp.BusinessId, emp.Email.Trim().ToLowerInvariant(), emp.DepartmentName);
            var normName = CrmTextAndDateRules.NormalizePersonName(emp.FullName);
            if (normName.Length > 0) byFullName.TryAdd(normName, entry);
            if (!string.IsNullOrWhiteSpace(entry.Item3)) byEmail.TryAdd(entry.Item3, entry);
        }

        return rawActors.Select(actor =>
        {
            var norm = CrmTextAndDateRules.NormalizePersonName(actor.CrmName);
            if (!byFullName.TryGetValue(norm, out var match) &&
                !byEmail.TryGetValue(norm.ToLowerInvariant(), out match))
            {
                return actor;
            }

            return actor with
            {
                MatchedEmployeeId = match.Id,
                EmployeeBusinessId = match.BusinessId,
                MatchedWorkEmail = match.Email,
                DepartmentName = match.Dept,
                HasGoogleChatIdentity = chatEmployeeIds.Contains(match.Id)
            };
        }).ToArray();
    }
}
