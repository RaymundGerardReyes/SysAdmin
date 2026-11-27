/**
 * EQ8_01_MigrationManifest.gs
 * Builds deterministic migration rehearsal manifest with FNV-1a hex fingerprint.
 */
function EQ8_fnv1aHex(text) {
  var hash = 2166136261;
  var str = String(text || '');
  for (var i = 0; i < str.length; i += 1) {
    hash ^= str.charCodeAt(i);
    hash = Math.imul(hash, 16777619) >>> 0;
  }
  return hash.toString(16).padStart(8, '0');
}

function EQ8_buildMigrationManifest(workbookId, contractKey, tabs) {
  var normalizedTabs = (tabs || []).map(function (t) {
    return {
      tabName: String(t.tabName),
      contractKey: String(t.contractKey),
      rowCount: Number(t.rowCount || 0)
    };
  });
  var canonicalJson = JSON.stringify({
    workbookId: String(workbookId),
    contractKey: String(contractKey),
    tabs: normalizedTabs
  });
  return Object.freeze({
    workbookId: String(workbookId),
    contractKey: String(contractKey),
    tabs: normalizedTabs,
    manifestHash: 'manifest-fnv1a-' + EQ8_fnv1aHex(canonicalJson),
    createdAtUtc: new Date().toISOString()
  });
}
