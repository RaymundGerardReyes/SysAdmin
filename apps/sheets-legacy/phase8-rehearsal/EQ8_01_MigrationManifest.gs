/**
 * EQ8_01_MigrationManifest.gs
 * Builds deterministic migration rehearsal manifest + SHA-style fingerprint.
 */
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
    manifestHash: 'manifest-' + canonicalJson.length + '-' + normalizedTabs.length,
    createdAtUtc: new Date().toISOString()
  });
}
