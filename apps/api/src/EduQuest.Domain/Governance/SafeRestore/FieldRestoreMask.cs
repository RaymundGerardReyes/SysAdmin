using EduQuest.Domain.Common;

namespace EduQuest.Domain.Governance.SafeRestore;

/// <summary>
/// Explicitly whitelisted field names selected for SafeRestore.
/// Permanently rejects immutable identity, audit, concurrency, and credential fields.
/// </summary>
public sealed record FieldRestoreMask
{
    private static readonly HashSet<string> ProtectedSystemFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "Id",
        "RowVersion",
        "CreatedAtUtc",
        "CreatedByActorId",
        "UpdatedAtUtc",
        "UpdatedByActorId",
        "CredentialVaultRef",
        "GoogleIdentity",
        "SubjectId"
    };

    public IReadOnlyCollection<string> Fields { get; }

    private FieldRestoreMask(IReadOnlyCollection<string> fields) => Fields = fields;

    public static FieldRestoreMask Create(IEnumerable<string> rawFields)
    {
        ArgumentNullException.ThrowIfNull(rawFields);

        var normalized = rawFields
            .Where(f => !string.IsNullOrWhiteSpace(f))
            .Select(f => f.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (normalized.Length == 0)
        {
            throw new DomainException(
                "RESTORE_FIELD_MASK_EMPTY",
                "At least one field must be selected in the restore mask.");
        }

        var forbidden = normalized.Where(f => ProtectedSystemFields.Contains(f)).ToArray();
        if (forbidden.Length > 0)
        {
            throw new DomainException(
                "RESTORE_PROTECTED_FIELD_FORBIDDEN",
                $"Protected system or credential fields cannot be restored via SafeRestore: {string.Join(", ", forbidden)}.");
        }

        return new FieldRestoreMask(normalized);
    }
}
