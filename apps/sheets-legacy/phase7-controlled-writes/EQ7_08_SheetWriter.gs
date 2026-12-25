/**
 * EQ7_08_SheetWriter.gs
 * Applies planned mutations to a Google Sheet or in-memory dry-run adapter.
 */
function EQ7_applyPlannedMutation(plan, sheetStore) {
  if (!sheetStore || typeof sheetStore.writeRow !== 'function') {
    throw new Error('EQ7_WRITER_STORE_MISSING: Sheet writer store is required.');
  }
  sheetStore.writeRow(plan.tabName, plan.targetKey, plan.nextValues);
  return Object.freeze({
    applied: true,
    tabName: plan.tabName,
    targetKey: plan.targetKey,
    rowVersion: plan.nextRowVersion
  });
}
