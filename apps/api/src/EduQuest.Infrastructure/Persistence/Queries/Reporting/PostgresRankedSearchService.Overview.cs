using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Access.Assignments;
using EduQuest.Domain.Access.Services;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Core.Departments;
using EduQuest.Domain.Core.Employees;
using EduQuest.Infrastructure.GoogleSheets.Synchronization;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Queries.Reporting;

public sealed partial class PostgresRankedSearchService
{
    public async Task<OverviewDashboardDto> GetWorkspaceOverviewAsync(CancellationToken ct)
    {
        var utcNow = timeProvider.GetUtcNow();
        var today = DateOnly.FromDateTime(utcNow.UtcDateTime);

        var activeDeptCount = await dbContext.Departments.AsNoTracking()
            .CountAsync(d => d.Status == DepartmentStatus.Active, ct);
        var activeEmpCount = await dbContext.Employees.AsNoTracking()
            .CountAsync(e => e.Status == EmploymentStatus.Active || e.Status == EmploymentStatus.Probationary, ct);
        var activeSvcCount = await dbContext.Services.AsNoTracking()
            .CountAsync(s => s.Status == ServiceStatus.Active, ct);

        var summaries = await subscriptionRepository.ListDueSummariesAsync(null, SubscriptionStatus.Active, today, ct);
        var upcomingCount = summaries.Count(s => s.CalculatedDueStatus is nameof(CalculatedDueStatus.DueSoon) or nameof(CalculatedDueStatus.Upcoming));
        var overdueCount = summaries.Count(s => s.CalculatedDueStatus == nameof(CalculatedDueStatus.Overdue));
        var unverifiedSubCount = summaries.Count(s => s.CalculatedDueStatus == nameof(CalculatedDueStatus.Unverified));

        var offboardedPendingCount = await dbContext.AccessAssignments.AsNoTracking()
            .Where(a => a.Status == EmployeeAccessStatus.PendingOffboarding)
            .Select(a => a.EmployeeId)
            .Distinct()
            .CountAsync(ct);

        var unverifiedAccCount = await dbContext.ServiceAccounts.AsNoTracking()
            .CountAsync(a => a.VerificationStatus == ProviderVerificationStatus.Unverified, ct);

        var lowerScopes = actorContext.Roles
            .Append(actorContext.ActorId)
            .Append("*")
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim().ToLowerInvariant())
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        var unreadNotifications = await dbContext.Notifications.AsNoTracking()
            .CountAsync(n => !n.IsRead && !n.IsDismissed && (lowerScopes.Contains(n.RecipientScope.ToLower()) || n.RecipientScope == "*"), ct);

        // Verified bills are listed by Billing.ListPaymentsDue, so nothing appears twice on Overview.
        var urgentSubs = summaries
            .Where(s => s.CalculatedDueStatus == nameof(CalculatedDueStatus.Unverified))
            .Take(10)
            .ToArray();

        var shadowCount = await dbContext.LoginRegistryShadowRows.AsNoTracking().CountAsync(ct);
        var lastObservedSync = await dbContext.LoginRegistryShadowRows.AsNoTracking()
            .OrderByDescending(x => x.LastObservedAtUtc)
            .Select(x => (DateTimeOffset?)x.LastObservedAtUtc)
            .FirstOrDefaultAsync(ct);
        var syncStatus = LoginRegistrySyncHealthEvaluator.Evaluate(shadowCount, lastObservedSync, utcNow);

        return new OverviewDashboardDto(
            ActiveDepartmentCount: activeDeptCount,
            ActiveEmployeeCount: activeEmpCount,
            ActiveServiceCount: activeSvcCount,
            UpcomingDueSubscriptionCount: upcomingCount,
            OverdueSubscriptionCount: overdueCount,
            UnverifiedSubscriptionCount: unverifiedSubCount,
            OffboardedEmployeesWithPendingAccessCount: offboardedPendingCount,
            UnverifiedServiceAccountCount: unverifiedAccCount,
            UnreadNotificationCount: unreadNotifications,
            LoginRegistrySyncStatus: syncStatus,
            LastLoginRegistrySyncAtUtc: lastObservedSync,
            UrgentSubscriptions: urgentSubs);
    }
}
