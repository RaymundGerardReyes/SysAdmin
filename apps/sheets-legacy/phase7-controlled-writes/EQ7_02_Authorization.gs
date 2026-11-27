/**
 * EQ7_02_Authorization.gs
 * Fail-closed role authorization for controlled sheet writes.
 */
var EQ7_ALLOWED_WRITE_ROLES = Object.freeze({
  UPDATE_REGISTRY_ROW: ['Admin', 'SecurityAdmin'],
  APPEND_AUDIT_NOTE: ['Admin', 'GovernanceAdmin', 'HRAdmin', 'ITOps', 'Finance'],
  MARK_STAGING_REHEARSAL: ['Admin', 'GovernanceAdmin']
});

function EQ7_authorizeWriteCommand(command, actorRoles) {
  var allowed = EQ7_ALLOWED_WRITE_ROLES[command.actionType];
  if (!allowed) {
    throw new Error('EQ7_FORBIDDEN_ACTION: Unsupported controlled write action ' + command.actionType);
  }
  var roles = Array.isArray(actorRoles) ? actorRoles : [];
  var isAuthorized = roles.some(function (r) {
    return allowed.indexOf(r) !== -1;
  });
  if (!isAuthorized) {
    throw new Error('EQ7_UNAUTHORIZED: Actor ' + command.actorEmail + ' lacks role for ' + command.actionType);
  }
  return true;
}
