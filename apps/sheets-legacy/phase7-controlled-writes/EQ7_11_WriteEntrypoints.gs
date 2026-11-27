/**
 * EQ7_11_WriteEntrypoints.gs
 * Orchestrates Authorize -> Validate -> Lock -> Plan -> Write -> Verify -> AppendAudit.
 */
function EQ7_executeControlledWrite(command, actorRoles, sheetStore, dryRun) {
  EQ7_authorizeWriteCommand(command, actorRoles);
  EQ7_validateWriteCommand(command);

  return EQ7_withDocumentLock(15000, function () {
    var currentRow = sheetStore.readRow(command.tabName, command.targetKey);
    var plan = EQ7_planMutation(command, currentRow);

    if (dryRun) {
      var dryAudit = EQ7_appendControlledAudit(command, { applied: false }, null);
      return Object.freeze({ mode: 'DryRun', plan: plan, audit: dryAudit, verified: false });
    }

    var writeOutcome = EQ7_applyPlannedMutation(plan, sheetStore);
    var verification = EQ7_verifyPersistedMutation(plan, sheetStore);
    var audit = EQ7_appendControlledAudit(command, writeOutcome, sheetStore);
    return Object.freeze({
      mode: 'Apply',
      plan: plan,
      verified: verification.verified,
      audit: audit
    });
  });
}
