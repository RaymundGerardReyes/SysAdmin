/**
 * EQ7_01_Commands.gs
 * Controlled command envelopes for Phase 7 sheet mutations (V8).
 */
function EQ7_createWriteCommand(actionType, tabName, targetKey, payload, expectedRowVersion, actorEmail, auditReason) {
  if (!actionType || !tabName || !targetKey) {
    throw new Error('EQ7_COMMAND_INVALID: actionType, tabName, and targetKey are required.');
  }
  return Object.freeze({
    commandId: 'cmd-' + Math.random().toString(36).slice(2, 10),
    actionType: String(actionType).trim(),
    tabName: String(tabName).trim(),
    targetKey: String(targetKey).trim(),
    payload: payload || {},
    expectedRowVersion: Number(expectedRowVersion || 0),
    actorEmail: String(actorEmail || '').trim().toLowerCase(),
    auditReason: String(auditReason || '').trim(),
    requestedAtUtc: new Date().toISOString()
  });
}
