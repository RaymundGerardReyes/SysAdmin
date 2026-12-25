/**
 * EQ7_09_AuditWriter.gs
 * Append-only audit log writer for Phase 7 controlled mutations.
 */
function EQ7_appendControlledAudit(command, outcome, sheetStore) {
  var auditEntry = Object.freeze({
    EventId: 'aud-' + command.commandId,
    CommandId: command.commandId,
    ActorEmail: command.actorEmail,
    ActionType: command.actionType,
    TargetKey: command.targetKey,
    Reason: command.auditReason,
    Outcome: outcome.applied ? 'Applied' : 'DryRun',
    OccurredAtUtc: new Date().toISOString()
  });

  if (sheetStore && typeof sheetStore.appendRow === 'function') {
    sheetStore.appendRow('ControlledAuditLog', auditEntry);
  }
  return auditEntry;
}
