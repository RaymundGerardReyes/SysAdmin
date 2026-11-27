/**
 * EQ8_05_RehearsalReportGenerator.gs
 * Generates final rehearsal report and exact ExecuteRehearsalRequest DTO
 * for POST /api/v1/migration/rehearsals.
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

function EQ8_toApiExecuteRehearsalRequest(manifest, reconciliation, stagingResult, isDryRun) {
  return Object.freeze({
    workbookId: manifest.workbookId,
    contractKey: manifest.contractKey,
    manifestHash: manifest.manifestHash,
    isDryRun: isDryRun !== false,
    sourceRowCount: Number(reconciliation.sourceRowCount),
    stagedValidCount: Number(reconciliation.stagedValidCount),
    quarantinedExceptionCount: Number(reconciliation.quarantinedExceptionCount),
    skippedEmptyCount: Number(reconciliation.skippedEmptyCount),
    provenanceSample: (stagingResult && Array.isArray(stagingResult.provenanceSample))
      ? stagingResult.provenanceSample
      : []
  });
}
