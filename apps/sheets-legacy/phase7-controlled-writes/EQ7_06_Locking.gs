/**
 * EQ7_06_Locking.gs
 * Document-level mutual exclusion wrapper around LockService.getDocumentLock().
 */
function EQ7_withDocumentLock(timeoutMs, fn) {
  var lock = typeof LockService !== 'undefined' ? LockService.getDocumentLock() : null;
  if (!lock) {
    return fn();
  }
  lock.waitLock(timeoutMs || 15000);
  try {
    return fn();
  } finally {
    lock.releaseLock();
  }
}
