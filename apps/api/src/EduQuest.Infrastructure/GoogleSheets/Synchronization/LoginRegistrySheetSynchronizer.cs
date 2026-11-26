using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Domain.Identity.Users;
using EduQuest.Domain.Migration.Sync;
using EduQuest.Infrastructure.GoogleSheets.Adapters;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.GoogleSheets.Synchronization;

public sealed class LoginRegistrySheetSynchronizer(
    EduQuestDbContext dbContext,
    IMigrationRepository migrationRepository,
    IReadOnlySheetGateway sheetGateway,
    TimeProvider timeProvider)
    : ILoginRegistrySyncService
{
    public async Task<LoginRegistrySyncResultDto> SynchronizeAsync(
        string mode,
        string? spreadsheetId,
        IReadOnlyList<LoginRegistrySheetEntry>? inlineRows,
        CancellationToken ct)
    {
        var utcNow = timeProvider.GetUtcNow();
        var entries = inlineRows;

        if (entries is null && !string.IsNullOrWhiteSpace(spreadsheetId))
        {
            var tabs = await sheetGateway.ReadWorkbookTabsAsync(spreadsheetId, ["LoginRegistry"], ct);
            var loginTab = tabs.FirstOrDefault(t => string.Equals(t.TabName, "LoginRegistry", StringComparison.OrdinalIgnoreCase));
            entries = loginTab is null
                ? []
                : ApplicationUsersV1SheetAdapter.ParseRows(loginTab.Rows)
                    .Select(r => new LoginRegistrySheetEntry(r.UserBusinessId, r.Email, r.DesiredEnabled))
                    .ToArray();
        }

        entries ??= [];

        var shadows = await migrationRepository.GetAllShadowRowsAsync(ct);
        var byEmail = shadows.ToDictionary(s => s.NormalizedEmail, StringComparer.OrdinalIgnoreCase);
        var diffs = LoginRegistryDiffEngine.ComputeDiff(entries, byEmail);

        var updatedShadows = 0;
        var updatedUsers = 0;
        var revokedSessions = 0;

        foreach (var diff in diffs.Where(d => d.HasChanged || string.Equals(mode, "FullReconcile", StringComparison.OrdinalIgnoreCase)))
        {
            var email = diff.Entry.Email.Trim().ToLowerInvariant();
            if (diff.IsNewRow)
            {
                await migrationRepository.AddShadowRowAsync(
                    LoginRegistryShadowRow.Create(email, diff.Entry.UserBusinessId, diff.Entry.DesiredEnabled, diff.RowContentHash, utcNow),
                    ct);
                updatedShadows++;
            }
            else if (byEmail.TryGetValue(email, out var existingShadow) && diff.HasChanged)
            {
                existingShadow.UpdateObservation(diff.Entry.DesiredEnabled, diff.RowContentHash, utcNow);
                updatedShadows++;
            }

            var user = await dbContext.ApplicationUsers
                .Include(u => u.Sessions)
                .FirstOrDefaultAsync(u => u.NormalizedEmail == email, ct);

            if (user is not null)
            {
                var targetDesired = diff.Entry.DesiredEnabled
                    ? RegistryDesiredStatus.Enabled
                    : RegistryDesiredStatus.Disabled;

                if (user.RegistryDesiredStatus != targetDesired)
                {
                    user.UpdateRegistryDesiredStatus(targetDesired);
                    updatedUsers++;

                    if (targetDesired == RegistryDesiredStatus.Disabled)
                    {
                        revokedSessions += user.RevokeAllSessions(
                            "LoginRegistry sheet disabled user login access.",
                            "system:login-registry-sync",
                            utcNow);
                    }
                }
            }
        }

        await dbContext.SaveChangesAsync(ct);

        return new LoginRegistrySyncResultDto(
            Mode: mode,
            ObservedRows: entries.Count,
            UpdatedShadowRows: updatedShadows,
            UpdatedUsers: updatedUsers,
            RevokedSessions: revokedSessions,
            CompletedAtUtc: utcNow);
    }

    public async Task<LoginRegistrySyncHealthDto> GetHealthAsync(CancellationToken ct)
    {
        var count = await dbContext.LoginRegistryShadowRows.AsNoTracking().CountAsync(ct);
        var lastObserved = await dbContext.LoginRegistryShadowRows.AsNoTracking()
            .OrderByDescending(x => x.LastObservedAtUtc)
            .Select(x => (DateTimeOffset?)x.LastObservedAtUtc)
            .FirstOrDefaultAsync(ct);

        return new LoginRegistrySyncHealthDto(count, lastObserved, "Healthy");
    }
}
