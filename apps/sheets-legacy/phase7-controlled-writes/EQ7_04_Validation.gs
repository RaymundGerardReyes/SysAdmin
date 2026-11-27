/**
 * EQ7_04_Validation.gs
 * Input & audit-reason validation before mutation planning.
 */
function EQ7_validateWriteCommand(command) {
  EQ7_assertWritableContract(command.tabName);
  if (!command.actorEmail || command.actorEmail.indexOf('@') === -1) {
    throw new Error('EQ7_VALIDATION_ACTOR: Valid actorEmail is required.');
  }
  if (!command.auditReason || command.auditReason.length < 5) {
    throw new Error('EQ7_VALIDATION_REASON: Provide an auditReason of at least 5 characters.');
  }
  if (command.actionType === 'UPDATE_REGISTRY_ROW' && typeof command.payload.DesiredEnabled !== 'boolean') {
    throw new Error('EQ7_VALIDATION_PAYLOAD: DesiredEnabled boolean is required.');
  }
  return true;
}
