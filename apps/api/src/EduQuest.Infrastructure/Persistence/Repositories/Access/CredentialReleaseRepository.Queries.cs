using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Access.Assignments;
using EduQuest.Domain.Access.Credentials;
using EduQuest.Domain.Notifications.Deliveries;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Access;

public sealed partial class CredentialReleaseRepository
{
    public async Task<CredentialReleaseStatusDto?> GetStatusByIdAsync(
        Guid releaseId,
        Guid? currentActorLinkedEmployeeId,
        DateTimeOffset utcNow,
        CancellationToken ct)
    {
        var row = await (
            from r in dbContext.CredentialReleases.AsNoTracking()
            join a in dbContext.AccessAssignments.AsNoTracking() on r.AccessAssignmentId equals a.Id
            join sa in dbContext.ServiceAccounts.AsNoTracking() on r.ServiceAccountId equals sa.Id
            join svc in dbContext.Services.AsNoTracking() on sa.ServiceId equals svc.Id
            join emp in dbContext.Employees.AsNoTracking() on r.RecipientEmployeeId equals emp.Id
            where r.Id == releaseId
            select new { Release = r, Assignment = a, Account = sa, Service = svc, Employee = emp }
        ).FirstOrDefaultAsync(ct);

        if (row is null) return null;

        var chatDelivery = await GetLatestChatDeliveryAsync(releaseId.ToString(), ct);
        return MapStatus(row.Release, row.Assignment, row.Account, row.Service.Name, row.Employee, currentActorLinkedEmployeeId, utcNow, chatDelivery);
    }

    public async Task<IReadOnlyList<CredentialReleaseStatusDto>> ListByAssignmentAsync(
        Guid assignmentId,
        Guid? currentActorLinkedEmployeeId,
        DateTimeOffset utcNow,
        CancellationToken ct)
    {
        var rows = await (
            from r in dbContext.CredentialReleases.AsNoTracking()
            join a in dbContext.AccessAssignments.AsNoTracking() on r.AccessAssignmentId equals a.Id
            join sa in dbContext.ServiceAccounts.AsNoTracking() on r.ServiceAccountId equals sa.Id
            join svc in dbContext.Services.AsNoTracking() on sa.ServiceId equals svc.Id
            join emp in dbContext.Employees.AsNoTracking() on r.RecipientEmployeeId equals emp.Id
            where r.AccessAssignmentId == assignmentId
            orderby r.CreatedAtUtc descending
            select new { Release = r, Assignment = a, Account = sa, Service = svc, Employee = emp }
        ).ToListAsync(ct);

        if (rows.Count == 0) return [];

        var subjectIds = rows.Select(x => x.Release.Id.ToString()).ToArray();
        var notifications = await dbContext.Notifications.AsNoTracking()
            .Where(n => n.SubjectEntityType == nameof(CredentialRelease) && subjectIds.Contains(n.SubjectEntityId))
            .Select(n => new { n.Id, n.SubjectEntityId })
            .ToListAsync(ct);

        var notifIds = notifications.Select(n => n.Id).ToArray();
        var deliveries = notifIds.Length == 0
            ? []
            : await dbContext.NotificationDeliveries.AsNoTracking()
                .Where(d => notifIds.Contains(d.NotificationId) && d.Channel == NotificationDelivery.GoogleChatChannel)
                .OrderByDescending(d => d.AttemptNumber)
                .ToListAsync(ct);

        var notifBySubject = notifications
            .GroupBy(n => n.SubjectEntityId)
            .ToDictionary(g => g.Key, g => g.First().Id);

        var latestByNotif = deliveries
            .GroupBy(d => d.NotificationId)
            .ToDictionary(g => g.Key, g => g.First());

        return rows.Select(row =>
        {
            CredentialReleaseNotificationSummaryDto? summary = null;
            if (notifBySubject.TryGetValue(row.Release.Id.ToString(), out var nid) &&
                latestByNotif.TryGetValue(nid, out var d))
            {
                summary = new CredentialReleaseNotificationSummaryDto(
                    d.Channel, d.Status.ToString(), d.AttemptNumber, d.ErrorCode, d.ErrorMessage, d.ExternalMessageId, d.AttemptedAtUtc);
            }
            return MapStatus(row.Release, row.Assignment, row.Account, row.Service.Name, row.Employee, currentActorLinkedEmployeeId, utcNow, summary);
        }).ToList();
    }

    private async Task<CredentialReleaseNotificationSummaryDto?> GetLatestChatDeliveryAsync(
        string releaseSubjectId,
        CancellationToken ct)
    {
        var notifId = await dbContext.Notifications.AsNoTracking()
            .Where(n => n.SubjectEntityType == nameof(CredentialRelease) && n.SubjectEntityId == releaseSubjectId)
            .Select(n => (Guid?)n.Id)
            .FirstOrDefaultAsync(ct);

        if (!notifId.HasValue) return null;

        var d = await dbContext.NotificationDeliveries.AsNoTracking()
            .Where(x => x.NotificationId == notifId.Value && x.Channel == NotificationDelivery.GoogleChatChannel)
            .OrderByDescending(x => x.AttemptNumber)
            .FirstOrDefaultAsync(ct);

        return d is null
            ? null
            : new CredentialReleaseNotificationSummaryDto(
                d.Channel, d.Status.ToString(), d.AttemptNumber, d.ErrorCode, d.ErrorMessage, d.ExternalMessageId, d.AttemptedAtUtc);
    }

    private static CredentialReleaseStatusDto MapStatus(
        CredentialRelease release,
        AccessAssignment assignment,
        ServiceAccount account,
        string serviceName,
        Domain.Core.Employees.Employee employee,
        Guid? currentActorLinkedEmployeeId,
        DateTimeOffset utcNow,
        CredentialReleaseNotificationSummaryDto? latestChatDelivery)
    {
        var lifecycle = release.GetLifecycleStatus(utcNow);
        var canRedeem =
            lifecycle == "Pending" &&
            currentActorLinkedEmployeeId.HasValue &&
            currentActorLinkedEmployeeId.Value == release.RecipientEmployeeId &&
            employee.IsCurrentlyEmployed &&
            assignment.Status == EmployeeAccessStatus.Active &&
            account.ExternalStatus is not (ExternalAccountStatus.Suspended or ExternalAccountStatus.Deactivated) &&
            account.CredentialVaultRef is not null &&
            account.HasStoredPassword &&
            string.Equals(
                account.CredentialVaultRef.ReferenceUri,
                release.CredentialVaultReferenceSnapshot.ReferenceUri,
                StringComparison.Ordinal);

        return new CredentialReleaseStatusDto(
            release.Id,
            release.AccessAssignmentId,
            account.ServiceId,
            serviceName,
            release.ServiceAccountId,
            account.AccountIdentifier.Value,
            account.DisplayLabel,
            account.IsSharedAccount,
            account.HasStoredPassword,
            release.RecipientEmployeeId,
            employee.BusinessId.Value,
            employee.Name.DerivedFullName,
            assignment.AccessRole,
            lifecycle,
            release.IssuedByActorId,
            release.CreatedAtUtc,
            release.ExpiresAtUtc,
            release.ConsumedAtUtc,
            release.RevokedAtUtc,
            release.RevocationReason,
            canRedeem,
            latestChatDelivery);
    }
}
