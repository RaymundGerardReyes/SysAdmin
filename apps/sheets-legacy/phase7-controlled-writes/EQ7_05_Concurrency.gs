/**
 * EQ7_05_Concurrency.gs
 * Optimistic rowVersion guard for controlled sheet row updates.
 */
function EQ7_assertRowVersionMatch(expectedRowVersion, currentRowVersion, targetKey) {
  var expected = Number(expectedRowVersion);
  var current = Number(currentRowVersion);
  if (!Number.isInteger(expected) || expected !== current) {
    throw new Error(
      'EQ7_CONCURRENCY_CONFLICT: Target ' +
        targetKey +
        ' expected rowVersion ' +
        expected +
        ' but live sheet has ' +
        current
    );
  }
  return current + 1;
}
