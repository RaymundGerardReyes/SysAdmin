/**
 * EQ8_04_CountAndKeyReconciler.gs
 * Enforces exact equation: SourceRowCount == StagedValidCount + QuarantinedExceptionCount + SkippedEmptyCount.
 */
function EQ8_reconcileCounts(snapshot, stagingResult) {
  var lhs = Number(snapshot.sourceRowCount);
  var rhs =
    Number(stagingResult.stagedValidCount) +
    Number(stagingResult.quarantinedExceptionCount) +
    Number(snapshot.skippedEmptyCount);

  return Object.freeze({
    sourceRowCount: lhs,
    stagedValidCount: stagingResult.stagedValidCount,
    quarantinedExceptionCount: stagingResult.quarantinedExceptionCount,
    skippedEmptyCount: snapshot.skippedEmptyCount,
    isCountEquationBalanced: lhs === rhs,
    verdict: lhs === rhs && stagingResult.quarantinedExceptionCount === 0 ? 'PASS' : 'BLOCKED'
  });
}
