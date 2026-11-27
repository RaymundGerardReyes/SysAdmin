/**
 * EQ8_05_RehearsalReportGenerator.gs
 * Generates final JSON scorecard matching MigrationReconciliationScorecardDto.
 */
function EQ8_generateRehearsalReport(manifest, reconciliation) {
  return Object.freeze({
    workbookId: manifest.workbookId,
    contractKey: manifest.contractKey,
    manifestHash: manifest.manifestHash,
    sourceRowCount: reconciliation.sourceRowCount,
    stagedValidCount: reconciliation.stagedValidCount,
    quarantinedExceptionCount: reconciliation.quarantinedExceptionCount,
    skippedEmptyCount: reconciliation.skippedEmptyCount,
    isCountEquationBalanced: reconciliation.isCountEquationBalanced,
    verdict: reconciliation.verdict,
    generatedAtUtc: new Date().toISOString()
  });
}
