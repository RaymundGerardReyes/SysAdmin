using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Domain.Identity.Users;
using EduQuest.Domain.Migration.Sync;
using EduQuest.Infrastructure.GoogleSheets.Adapters;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EduQuest.Infrastructure.GoogleSheets.Synchronization;

public sealed class LoginRegistrySheetSynchronizer(
    EduQuestDbContext dbContext,
    IMigrationRepository migrationRepository,
    IReadOnlySheetGateway sheetGateway,
    TimeProvider timeProvider,
    IOptions<GoogleSheetsOptions>? options = null)
    : ILoginRegistrySyncService
{
    public async Task<LoginRegistrySyncResultDto> SynchronizeAsync(
        string mode,
        string? spreadsheetId,
        IReadOnlyList<LoginRegistrySheetEntry>? inlineRows,
        CancellationToken ct)
    {
        var utcNow = timeProvider.GetUtcNow();
        var isFullReconcile = string.Equals(mode, "FullReconcile", StringComparison.OrdinalIgnoreCase);
        var entries = inlineRows;

        if (entries is null && !string.IsNullOrWhiteSpace(spreadsheetId))
        {
            var tabName = string.IsNullOrWhiteSpace(options?.Value.LoginRegistryTabName)
                ? "LoginRegistry"
                : options!.Value.LoginRegistryTabName.Trim();
            var tabs = await sheetGateway.ReadWorkbookTabsAsync(spreadsheetId, [tabName], ct);
            var loginTab = tabs.FirstOrDefault(t => string.Equals(t.TabName, tabName, StringComparison.OrdinalIgnoreCase));
            entries = loginTab is null
                ? []
                : ApplicationUsersV1SheetAdapter.ParseRows(loginTab.Rows)
                    .Where(r => !string.IsNullOrWhiteSpace(r.Email))
                    .Select(r => new LoginRegistrySheetEntry(r.UserBusinessId, r.Email, r.DesiredEnabled))
                    .ToArray();
        }

        // Deduplicate sheet rows by normalized email (last-write-wins) so duplicate entries cannot collide
        var deduped = new Dictionary<string, LoginRegistrySheetEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in entries ?? [])
        {
            var norm = entry.Email?.Trim().ToLowerInvariant();
            if (!string.IsNullOrWhiteSpace(norm)) deduped[norm] = entry;
        }
        var uniqueEntries = deduped.Values.ToArray();

        var shadows = await migrationRepository.GetAllShadowRowsAsync(ct);
        var byEmail = shadows.ToDictionary(s => s.NormalizedEmail, StringComparer.OrdinalIgnoreCase);
        var diffs = LoginRegistryDiffEngine.ComputeDiff(uniqueEntries, byEmail);

        var updatedShadows = 0;
        var updatedUsers = 0;
        var revokedSessions = 0;

        foreach (var diff in diffs.Where(d => d.HasChanged || isFullReconcile))
        {
            var email = diff.Entry.Email.Trim().ToLowerInvariant();
            if (diff.IsNewRow)
            {
                await migrationRepository.AddShadowRowAsync(
                    LoginRegistryShadowRow.Create(email, diff.Entry.UserBusinessId, diff.Entry.DesiredEnabled, diff.RowContentHash, utcNow),
                    ct);
                updatedShadows++;
            }
            else if (byEmail.TryGetValue(email, out var existingShadow))
            {
                existingShadow.UpdateObservation(diff.Entry.DesiredEnabled, diff.RowContentHash, utcNow);
                updatedShadows++;
            }

            var (uDelta, sDelta) = await ReconcileUserDesiredStatusAsync(
                email,
                diff.Entry.DesiredEnabled ? RegistryDesiredStatus.Enabled : RegistryDesiredStatus.Disabled,
                "LoginRegistry sheet disabled user login access.",
                utcNow,
                ct);
            updatedUsers += uDelta;
            revokedSessions += sDelta;
        }

        // Deletion detection: on non-empty FullReconcile, disable previously active shadow rows absent from sheet
        if (isFullReconcile && uniqueEntries.Length > 0)
        {
            foreach (var shadow in shadows.Where(s => s.SheetDesiredEnabled && !deduped.ContainsKey(s.NormalizedEmail)))
            {
                var deletedHash = LoginRegistryDiffEngine.ComputeRowHash("REMOVED", shadow.NormalizedEmail, false);
                shadow.UpdateObservation(false, deletedHash, utcNow);
                updatedShadows++;

                var (uDelta, sDelta) = await ReconcileUserDesiredStatusAsync(
                    shadow.NormalizedEmail,
                    RegistryDesiredStatus.Disabled,
                    "User removed from LoginRegistry sheet during FullReconcile.",
                    utcNow,
                    ct);
                updatedUsers += uDelta;
                revokedSessions += sDelta;
            }
        }

        await dbContext.SaveChangesAsync(ct);

        return new LoginRegistrySyncResultDto(mode, uniqueEntries.Length, updatedShadows, updatedUsers, revokedSessions, utcNow);
    }

    public async Task<LoginRegistrySyncHealthDto> GetHealthAsync(CancellationToken ct)
    {
        var count = await dbContext.LoginRegistryShadowRows.AsNoTracking().CountAsync(ct);
        var lastObserved = await dbContext.LoginRegistryShadowRows.AsNoTracking()
            .OrderByDescending(x => x.LastObservedAtUtc)
            .Select(x => (DateTimeOffset?)x.LastObservedAtUtc)
            .FirstOrDefaultAsync(ct);

        var status = LoginRegistrySyncHealthEvaluator.Evaluate(count, lastObserved, timeProvider.GetUtcNow());
        return new LoginRegistrySyncHealthDto(count, lastObserved, status);
    }

    private async Task<(int UsersUpdated, int SessionsRevoked)> ReconcileUserDesiredStatusAsync(
        string normalizedEmail,
        RegistryDesiredStatus targetDesired,
        string revokeReason,
        DateTimeOffset utcNow,
        CancellationToken ct)
    {
        var user = await dbContext.ApplicationUsers
            .Include(u => u.Sessions)
            .FirstOrDefaultAsync(u => u.NormalizedEmail == normalizedEmail, ct);

        if (user is null || user.RegistryDesiredStatus == targetDesired)
            return (0, 0);

        user.UpdateRegistryDesiredStatus(targetDesired);
        var revoked = targetDesired == RegistryDesiredStatus.Disabled
            ? user.RevokeAllSessions(revokeReason, "system:login-registry-sync", utcNow)
            : 0;
        return (1, revoked);
    }
}
