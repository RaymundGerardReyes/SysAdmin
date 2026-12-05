using System.Text.Json;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Identity.Users;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Governance;

public sealed class ApplicationUserSafeRestoreApplier(EduQuestDbContext dbContext)
    : ISafeRestoreTargetApplier
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly HashSet<string> Supported = new(StringComparer.OrdinalIgnoreCase) { nameof(ApplicationUser.DisplayName), nameof(ApplicationUser.RegistryDesiredStatus) };
    public string EntityType => nameof(ApplicationUser);

    public async Task<LiveRecordSnapshot?> GetLiveSnapshotAsync(string entityId, CancellationToken ct)
    {
        if (!Guid.TryParse(entityId, out var id))
            return null;

        var user = await dbContext.ApplicationUsers.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
            return null;

        var snapshot = new Dictionary<string, object?>
        {
            ["Id"] = user.Id,
            ["BusinessId"] = user.BusinessId.Value,
            ["NormalizedEmail"] = user.NormalizedEmail,
            ["DisplayName"] = user.DisplayName,
            ["Status"] = user.Status.ToString(),
            ["RegistryDesiredStatus"] = user.RegistryDesiredStatus.ToString(),
            ["EmploymentStanding"] = user.EmploymentStanding.ToString(),
            ["RowVersion"] = user.RowVersion
        };

        return new LiveRecordSnapshot(
            EntityType,
            user.Id.ToString(),
            user.RowVersion,
            JsonSerializer.Serialize(snapshot, JsonOptions));
    }

    public async Task<bool> ApplyRestoredFieldsAsync(
        string entityId,
        long expectedRowVersion,
        IReadOnlyDictionary<string, string?> fieldValuesJson,
        CancellationToken ct)
    {
        if (!Guid.TryParse(entityId, out var id) || !SafeRestoreFieldGuard.AllSupported(fieldValuesJson, Supported))
            return false;

        var user = await dbContext.ApplicationUsers.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
            return false;

        dbContext.Entry(user).Property(u => u.RowVersion).OriginalValue = expectedRowVersion;

        foreach (var (field, jsonValue) in fieldValuesJson)
        {
            if (string.Equals(field, nameof(ApplicationUser.DisplayName), StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(jsonValue))
            {
                var restoredName = JsonSerializer.Deserialize<string>(jsonValue, JsonOptions);
                if (!string.IsNullOrWhiteSpace(restoredName))
                {
                    user.RestoreDisplayName(restoredName);
                }
            }
            else if (string.Equals(field, nameof(ApplicationUser.RegistryDesiredStatus), StringComparison.OrdinalIgnoreCase) &&
                     !string.IsNullOrWhiteSpace(jsonValue))
            {
                var statusName = JsonSerializer.Deserialize<string>(jsonValue, JsonOptions);
                if (Enum.TryParse<RegistryDesiredStatus>(statusName, ignoreCase: true, out var parsed))
                {
                    user.UpdateRegistryDesiredStatus(parsed);
                }
            }
        }

        return true;
    }
}
