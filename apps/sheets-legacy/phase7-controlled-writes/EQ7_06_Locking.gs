/**
 * EQ7_06_Locking.gs
 * Bounded document-level mutual exclusion wrapper around LockService.getDocumentLock().
 */
function EQ7_withDocumentLock(timeoutMs, fn) {
  var boundedMs = Math.min(Math.max(Number(timeoutMs || 15000), 1000), 30000);
  var lock = typeof LockService !== 'undefined' ? LockService.getDocumentLock() : null;
  if (!lock) {
    return fn();
  }
  var acquired = typeof lock.tryLock === 'function' ? lock.tryLock(boundedMs) : (lock.waitLock(boundedMs), true);
  if (!acquired) {
    throw new Error('EQ7_LOCK_TIMEOUT: Could not acquire Google Sheets document lock within ' + boundedMs + 'ms.');
  }
  try {
    return fn();
  } finally {
    lock.releaseLock();
  }
}
