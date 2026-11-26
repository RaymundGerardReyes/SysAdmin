namespace EduQuest.Domain.Migration.Rehearsals;

public sealed record ReconciliationVerdict(
    bool IsBalanced,
    ReconciliationStatus Status,
    int DeltaRows,
    string Summary);

/// <summary>
/// Enforces the strict conservation equation:
/// SourceRowCount == StagedValidCount + QuarantinedExceptionCount + SkippedEmptyCount
/// AND zero unresolved blocking exceptions before Passed status is awarded.
/// </summary>
public static class ReconciliationEquationPolicy
{
    public static ReconciliationVerdict Evaluate(
        int sourceRowCount,
        int stagedValidCount,
        int quarantinedExceptionCount,
        int skippedEmptyCount,
        int unresolvedBlockingCount)
    {
        var accounted = stagedValidCount + quarantinedExceptionCount + skippedEmptyCount;
        var delta = sourceRowCount - accounted;

        if (delta != 0)
        {
            return new ReconciliationVerdict(
                false,
                ReconciliationStatus.FailedParityMismatch,
                delta,
                $"Count parity failed: Source={sourceRowCount}, Accounted={accounted} (Delta={delta}).");
        }

        if (unresolvedBlockingCount > 0)
        {
            return new ReconciliationVerdict(
                true,
                ReconciliationStatus.BlockedByQualityGates,
                0,
                $"Row conservation balanced ({sourceRowCount}), but {unresolvedBlockingCount} blocking quality exception(s) remain unresolved.");
        }

        return new ReconciliationVerdict(
            true,
            ReconciliationStatus.Passed,
            0,
            $"100% count conservation verified ({sourceRowCount} source rows = {stagedValidCount} staged + {quarantinedExceptionCount} quarantined + {skippedEmptyCount} empty).");
    }
}
