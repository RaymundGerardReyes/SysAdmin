namespace EduQuest.Domain.Common;

/// <summary>
/// Monotonic concurrency version persisted as an explicit column so tokens remain portable across
/// RecordVersion snapshots, SafeRestore diffs, HTTP ETags, and pg_dump/restore cycles.
/// </summary>
public interface IOptimisticConcurrency
{
    long RowVersion { get; }
    void IncrementRowVersion();
}
