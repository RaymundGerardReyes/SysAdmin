/**
 * EQ7_10_Verification.gs
 * Post-write readback verification ensuring persisted rowVersion, checksum, and payload fields match plan.
 */
function EQ7_verifyPersistedMutation(plan, sheetStore) {
  var persisted = sheetStore.readRow(plan.tabName, plan.targetKey);
  if (!persisted || Number(persisted.RowVersion) !== Number(plan.nextRowVersion)) {
    throw new Error('EQ7_POST_WRITE_VERIFICATION_FAILED: RowVersion mismatch after write.');
  }

  var persistedChecksum = EQ7_computeRowChecksum(persisted);
  if (plan.nextRowChecksum && persistedChecksum !== plan.nextRowChecksum) {
    throw new Error('EQ7_POST_WRITE_CHECKSUM_MISMATCH: Persisted row checksum diverged from planned write.');
  }

  return Object.freeze({
    verified: true,
    rowVersion: persisted.RowVersion,
    rowChecksum: persistedChecksum
  });
}
