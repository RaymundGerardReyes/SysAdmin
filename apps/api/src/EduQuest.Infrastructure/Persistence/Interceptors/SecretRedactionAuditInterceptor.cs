using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace EduQuest.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Defense-in-depth persistence guard (OWASP ASVS V7 / PH DPA RA 10173).
/// Automatically scrubs sensitive JSON keys and bearer/token values from any entity stored
/// in the 'governance' schema before SQL INSERT/UPDATE executes.
/// </summary>
public sealed class SecretRedactionAuditInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        RedactGovernanceAuditPayloads(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        RedactGovernanceAuditPayloads(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void RedactGovernanceAuditPayloads(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified))
            {
                continue;
            }

            if (!string.Equals(entry.Metadata.GetSchema(), "governance", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            foreach (var property in entry.Properties)
            {
                if (property.Metadata.ClrType != typeof(string) || property.CurrentValue is not string raw || raw.Length == 0)
                {
                    continue;
                }

                var scrubbed = SecretRedactionSanitizer.Scrub(raw);
                if (!string.Equals(raw, scrubbed, StringComparison.Ordinal))
                {
                    property.CurrentValue = scrubbed;
                }
            }
        }
    }
}
