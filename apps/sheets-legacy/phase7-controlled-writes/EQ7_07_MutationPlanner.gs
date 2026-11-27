/**
 * EQ7_07_MutationPlanner.gs
 * Pure dry-run mutation planner producing deterministic cell diffs without side effects.
 */
function EQ7_planMutation(command, currentRowSnapshot) {
  var nextVersion = EQ7_assertRowVersionMatch(
    command.expectedRowVersion,
    currentRowSnapshot ? currentRowSnapshot.RowVersion : 0,
    command.targetKey
  );

  return Object.freeze({
    commandId: command.commandId,
    tabName: command.tabName,
    targetKey: command.targetKey,
    previousValues: currentRowSnapshot || {},
    nextValues: Object.assign({}, currentRowSnapshot || {}, command.payload, {
      RowVersion: nextVersion,
      UpdatedAtUtc: command.requestedAtUtc
    }),
    nextRowVersion: nextVersion
  });
}
