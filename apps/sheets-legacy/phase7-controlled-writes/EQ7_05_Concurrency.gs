/**
 * EQ7_05_Concurrency.gs
 * Optimistic rowVersion + deterministic row checksum guard for controlled sheet row updates.
 */
function EQ7_computeRowChecksum(rowSnapshot) {
  var source = rowSnapshot || {};
  var keys = Object.keys(source)
    .filter(function (k) { return k !== 'RowChecksum' && k !== 'UpdatedAtUtc'; })
    .sort();
  var canonical = keys.map(function (k) { return k + '=' + JSON.stringify(source[k]); }).join('|');
  var hash = 2166136261;
  for (var i = 0; i < canonical.length; i += 1) {
    hash ^= canonical.charCodeAt(i);
    hash = Math.imul(hash, 16777619) >>> 0;
  }
  return 'fnv1a-' + hash.toString(16).padStart(8, '0');
}

function EQ7_assertRowVersionMatch(expectedRowVersion, currentRowVersion, targetKey, expectedChecksum, currentRowSnapshot) {
  var expected = Number(expectedRowVersion);
  var current = Number(currentRowVersion);
  if (!Number.isInteger(expected) || expected !== current) {
    throw new Error(
      'EQ7_CONCURRENCY_CONFLICT: Target ' + targetKey + ' expected rowVersion ' + expected + ' but live sheet has ' + current
    );
  }
  if (expectedChecksum && currentRowSnapshot) {
    var liveChecksum = EQ7_computeRowChecksum(currentRowSnapshot);
    if (String(expectedChecksum) !== liveChecksum) {
      throw new Error(
        'EQ7_CHECKSUM_DRIFT: Target ' + targetKey + ' was edited out-of-band (expected ' + expectedChecksum + ', live ' + liveChecksum + ').'
      );
    }
  }
  return current + 1;
}
