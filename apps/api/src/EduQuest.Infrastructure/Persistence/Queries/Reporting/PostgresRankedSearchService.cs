using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Access.Assignments;
using EduQuest.Domain.Access.Services;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Core.Departments;
using EduQuest.Domain.Core.Employees;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EduQuest.Infrastructure.Persistence.Queries.Reporting;

public sealed class PostgresRankedSearchService(
    NpgsqlDataSource dataSource,
    EduQuestDbContext dbContext,
    ISubscriptionRepository subscriptionRepository,
    IServerAuthorizationService authorizationService,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IReportingSearchService
{
    public async Task<RankedSearchResultDto> ExecuteAuthorizedSearchAsync(
        string queryText,
        string? domainCategory,
        int limit,
        CancellationToken ct)
    {
        var trimmed = queryText.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return new RankedSearchResultDto(string.Empty, 0, []);
        }

        // Authorization-first gate: evaluate domain read permissions BEFORE adding SQL branches (zero post-filtering leaks).
        var canReadEmployees = MatchesCategory(domainCategory, "Core") &&
            (await authorizationService.AuthorizeAsync(new AuthorizationRequest("Core.ListEmployees", false, nameof(Employee), null), ct)).IsAllowed;
        var canReadDepartments = MatchesCategory(domainCategory, "Core") &&
            (await authorizationService.AuthorizeAsync(new AuthorizationRequest("Core.ListDepartments", false, nameof(Department), null), ct)).IsAllowed;
        var canReadAccess = MatchesCategory(domainCategory, "Access") &&
            (await authorizationService.AuthorizeAsync(new AuthorizationRequest("Access.ListServices", false, nameof(Service), null), ct)).IsAllowed;
        var canReadBilling = MatchesCategory(domainCategory, "Billing") &&
            (await authorizationService.AuthorizeAsync(new AuthorizationRequest("Billing.GetSubscriptionDueSummary", false, nameof(Subscription), null), ct)).IsAllowed;

        var branches = new List<string>(5);

        if (canReadEmployees)
        {
            branches.Add("""
                SELECT
                    'Core' AS domain_category,
                    'Employee' AS entity_type,
                    e.id::text AS entity_id,
                    e.employee_business_id AS business_id,
                    e.derived_full_name AS title,
                    e.job_title || ' • ' || e.work_email AS subtitle,
                    '/core/employees/' || e.id::text AS route_path,
                    CASE
                        WHEN UPPER(e.employee_business_id) = @upperExact THEN 1
                        WHEN UPPER(e.employee_business_id) LIKE @upperPrefix THEN 2
                        WHEN LOWER(e.work_email) = @lowerExact OR LOWER(e.derived_full_name) = @lowerExact THEN 3
                        WHEN to_tsvector('simple', coalesce(e.derived_full_name, '') || ' ' || coalesce(e.job_title, '') || ' ' || coalesce(e.work_email, '')) @@ plainto_tsquery('simple', @rawQuery) THEN 4
                        ELSE 5
                    END AS match_tier,
                    ts_rank_cd(to_tsvector('simple', coalesce(e.derived_full_name, '') || ' ' || coalesce(e.job_title, '') || ' ' || coalesce(e.work_email, '')), plainto_tsquery('simple', @rawQuery))::double precision AS rank_score
                FROM core.employees e
                WHERE NOT EXISTS (
                    SELECT 1 FROM governance.document_section_visibility v
                    WHERE v.document_key = 'workspace' AND v.section_path IN ('core', 'core/employees') AND v.is_hidden = true
                )
                AND (
                    UPPER(e.employee_business_id) LIKE @upperPrefix
                    OR e.derived_full_name ILIKE @likePattern
                    OR e.work_email ILIKE @likePattern
                    OR e.job_title ILIKE @likePattern
                    OR to_tsvector('simple', coalesce(e.derived_full_name, '') || ' ' || coalesce(e.job_title, '') || ' ' || coalesce(e.work_email, '')) @@ plainto_tsquery('simple', @rawQuery)
                )
                """);
        }

        if (canReadDepartments)
        {
            branches.Add("""
                SELECT
                    'Core' AS domain_category,
                    'Department' AS entity_type,
                    d.id::text AS entity_id,
                    d.department_business_id AS business_id,
                    d.name AS title,
                    coalesce(d.description, 'Department') AS subtitle,
                    '/core/departments/' || d.id::text AS route_path,
                    CASE
                        WHEN UPPER(d.department_business_id) = @upperExact THEN 1
                        WHEN UPPER(d.department_business_id) LIKE @upperPrefix THEN 2
                        WHEN LOWER(d.name) = @lowerExact THEN 3
                        WHEN to_tsvector('simple', coalesce(d.name, '') || ' ' || coalesce(d.description, '')) @@ plainto_tsquery('simple', @rawQuery) THEN 4
                        ELSE 5
                    END AS match_tier,
                    ts_rank_cd(to_tsvector('simple', coalesce(d.name, '') || ' ' || coalesce(d.description, '')), plainto_tsquery('simple', @rawQuery))::double precision AS rank_score
                FROM core.departments d
                WHERE NOT EXISTS (
                    SELECT 1 FROM governance.document_section_visibility v
                    WHERE v.document_key = 'workspace' AND v.section_path IN ('core', 'core/departments') AND v.is_hidden = true
                )
                AND (
                    UPPER(d.department_business_id) LIKE @upperPrefix
                    OR d.name ILIKE @likePattern
                    OR coalesce(d.description, '') ILIKE @likePattern
                )
                """);
        }

        if (canReadAccess)
        {
            branches.Add("""
                SELECT
                    'Access' AS domain_category,
                    'Service' AS entity_type,
                    s.id::text AS entity_id,
                    s.service_business_id AS business_id,
                    s.name AS title,
                    s.category || coalesce(' • ' || s.provider_vendor, '') AS subtitle,
                    '/access/services/' || s.id::text AS route_path,
                    CASE
                        WHEN UPPER(s.service_business_id) = @upperExact THEN 1
                        WHEN UPPER(s.service_business_id) LIKE @upperPrefix THEN 2
                        WHEN LOWER(s.name) = @lowerExact THEN 3
                        WHEN to_tsvector('simple', coalesce(s.name, '') || ' ' || coalesce(s.category, '') || ' ' || coalesce(s.provider_vendor, '')) @@ plainto_tsquery('simple', @rawQuery) THEN 4
                        ELSE 5
                    END AS match_tier,
                    ts_rank_cd(to_tsvector('simple', coalesce(s.name, '') || ' ' || coalesce(s.category, '')), plainto_tsquery('simple', @rawQuery))::double precision AS rank_score
                FROM access.services s
                WHERE NOT EXISTS (
                    SELECT 1 FROM governance.document_section_visibility v
                    WHERE v.document_key = 'workspace' AND v.section_path IN ('access', 'access/services') AND v.is_hidden = true
                )
                AND (
                    UPPER(s.service_business_id) LIKE @upperPrefix
                    OR s.name ILIKE @likePattern
                    OR s.category ILIKE @likePattern
                    OR coalesce(s.provider_vendor, '') ILIKE @likePattern
                )
                """);
        }

        if (canReadBilling)
        {
            branches.Add("""
                SELECT
                    'Billing' AS domain_category,
                    'Subscription' AS entity_type,
                    sub.id::text AS entity_id,
                    sub.subscription_business_id AS business_id,
                    sub.plan_name AS title,
                    sub.currency_code || ' ' || sub.expected_amount::text AS subtitle,
                    '/billing/subscriptions/' || sub.id::text AS route_path,
                    CASE
                        WHEN UPPER(sub.subscription_business_id) = @upperExact THEN 1
                        WHEN UPPER(sub.subscription_business_id) LIKE @upperPrefix THEN 2
                        WHEN LOWER(sub.plan_name) = @lowerExact THEN 3
                        WHEN to_tsvector('simple', coalesce(sub.plan_name, '')) @@ plainto_tsquery('simple', @rawQuery) THEN 4
                        ELSE 5
                    END AS match_tier,
                    ts_rank_cd(to_tsvector('simple', coalesce(sub.plan_name, '')), plainto_tsquery('simple', @rawQuery))::double precision AS rank_score
                FROM billing.subscriptions sub
                WHERE NOT EXISTS (
                    SELECT 1 FROM governance.document_section_visibility v
                    WHERE v.document_key = 'workspace' AND v.section_path IN ('billing', 'billing/subscriptions') AND v.is_hidden = true
                )
                AND (
                    UPPER(sub.subscription_business_id) LIKE @upperPrefix
                    OR sub.plan_name ILIKE @likePattern
                )
                """);
        }

        if (branches.Count == 0)
        {
            return new RankedSearchResultDto(trimmed, 0, []);
        }

        var sql = $"""
            SELECT domain_category, entity_type, entity_id, business_id, title, subtitle, route_path, match_tier, rank_score
            FROM (
                {string.Join("\nUNION ALL\n", branches)}
            ) ranked
            ORDER BY match_tier ASC, rank_score DESC, title ASC, entity_id ASC
            LIMIT @limit;
            """;

        var hits = new List<RankedSearchHitDto>(limit);
        await using var cmd = dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("rawQuery", trimmed);
        cmd.Parameters.AddWithValue("upperExact", trimmed.ToUpperInvariant());
        cmd.Parameters.AddWithValue("upperPrefix", $"{trimmed.ToUpperInvariant()}%");
        cmd.Parameters.AddWithValue("lowerExact", trimmed.ToLowerInvariant());
        cmd.Parameters.AddWithValue("likePattern", $"%{trimmed}%");
        cmd.Parameters.AddWithValue("limit", limit);

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            hits.Add(new RankedSearchHitDto(
                DomainCategory: reader.GetString(0),
                EntityType: reader.GetString(1),
                EntityId: reader.GetString(2),
                BusinessId: reader.GetString(3),
                Title: reader.GetString(4),
                Subtitle: reader.GetString(5),
                RoutePath: reader.GetString(6),
                MatchTier: reader.GetInt32(7),
                RankScore: reader.GetDouble(8)));
        }

        return new RankedSearchResultDto(trimmed, hits.Count, hits);
    }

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

        var unreadNotifications = await dbContext.Notifications.AsNoTracking()
            .CountAsync(n => !n.IsRead && !n.IsDismissed && (n.RecipientScope == "*" || n.RecipientScope == actorContext.ActorId), ct);

        var urgentSubs = summaries
            .Where(s => s.CalculatedDueStatus is nameof(CalculatedDueStatus.Overdue) or nameof(CalculatedDueStatus.DueSoon) or nameof(CalculatedDueStatus.Unverified))
            .Take(10)
            .ToArray();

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
            LoginRegistrySyncStatus: "Healthy",
            LastLoginRegistrySyncAtUtc: utcNow,
            UrgentSubscriptions: urgentSubs);
    }

    private static bool MatchesCategory(string? filter, string expected) =>
        string.IsNullOrWhiteSpace(filter) || string.Equals(filter.Trim(), expected, StringComparison.OrdinalIgnoreCase);
}
