/**
 * EQ7_07_MutationPlanner.gs
 * Pure dry-run mutation planner producing deterministic cell diffs + next checksum without side effects.
 */
function EQ7_planMutation(command, currentRowSnapshot) {
  var nextVersion = EQ7_assertRowVersionMatch(
    command.expectedRowVersion,
    currentRowSnapshot ? currentRowSnapshot.RowVersion : 0,
    command.targetKey,
    command.payload && command.payload._expectedRowChecksum ? command.payload._expectedRowChecksum : null,
    currentRowSnapshot
  );

  var cleanPayload = Object.assign({}, command.payload || {});
  delete cleanPayload._expectedRowChecksum;

  var nextValues = Object.assign({}, currentRowSnapshot || {}, cleanPayload, {
    RowVersion: nextVersion,
    UpdatedAtUtc: command.requestedAtUtc
  });
  nextValues.RowChecksum = EQ7_computeRowChecksum(nextValues);

  return Object.freeze({
    commandId: command.commandId,
    tabName: command.tabName,
    targetKey: command.targetKey,
    previousValues: currentRowSnapshot || {},
    nextValues: nextValues,
    nextRowVersion: nextVersion,
    nextRowChecksum: nextValues.RowChecksum
  });
}
