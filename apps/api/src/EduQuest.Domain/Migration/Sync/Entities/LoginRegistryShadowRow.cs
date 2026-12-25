using EduQuest.Domain.Common;

namespace EduQuest.Domain.Migration.Sync;

public sealed class LoginRegistryShadowRow : AuditableEntity<Guid>
{
    private LoginRegistryShadowRow(
        Guid id,
        string normalizedEmail,
        string userBusinessId,
        bool sheetDesiredEnabled,
        string rowContentHash,
        DateTimeOffset lastObservedAtUtc)
        : base(id)
    {
        NormalizedEmail = normalizedEmail;
        UserBusinessId = userBusinessId;
        SheetDesiredEnabled = sheetDesiredEnabled;
        RowContentHash = rowContentHash;
        LastObservedAtUtc = lastObservedAtUtc;
    }

    private LoginRegistryShadowRow()
    {
        NormalizedEmail = string.Empty;
        UserBusinessId = string.Empty;
        RowContentHash = string.Empty;
    }

    public string NormalizedEmail { get; private set; }
    public string UserBusinessId { get; private set; }
    public bool SheetDesiredEnabled { get; private set; }
    public string RowContentHash { get; private set; }
    public DateTimeOffset LastObservedAtUtc { get; private set; }

    public static LoginRegistryShadowRow Create(
        string normalizedEmail,
        string userBusinessId,
        bool sheetDesiredEnabled,
        string rowContentHash,
        DateTimeOffset utcNow) =>
        new(
            Guid.CreateVersion7(),
            normalizedEmail.Trim().ToLowerInvariant(),
            userBusinessId.Trim().ToUpperInvariant(),
            sheetDesiredEnabled,
            rowContentHash.Trim(),
            utcNow);

    public void UpdateObservation(bool sheetDesiredEnabled, string rowContentHash, DateTimeOffset utcNow)
    {
        SheetDesiredEnabled = sheetDesiredEnabled;
        RowContentHash = rowContentHash.Trim();
        LastObservedAtUtc = utcNow;
    }
}
