/**
 * EQ7_10_Verification.gs
 * Post-write readback verification ensuring persisted rowVersion matches planned version.
 */
function EQ7_verifyPersistedMutation(plan, sheetStore) {
  var persisted = sheetStore.readRow(plan.tabName, plan.targetKey);
  if (!persisted || Number(persisted.RowVersion) !== Number(plan.nextRowVersion)) {
    throw new Error('EQ7_POST_WRITE_VERIFICATION_FAILED: RowVersion mismatch after write.');
  }
  return Object.freeze({ verified: true, rowVersion: persisted.RowVersion });
}
