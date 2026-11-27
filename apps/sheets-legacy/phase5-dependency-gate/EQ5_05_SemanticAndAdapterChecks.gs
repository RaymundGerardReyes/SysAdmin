function EQ5_runSemanticAndAdapterChecks(ctx) {
  for (const tab of ctx.tabs) {
    const contractKey = EQ1_resolveContractKeyForTab(tab.tabName);
    if (!contractKey) continue;

    if (contractKey === 'ThirdPartyLegacyV1') {
      ctx.findings.push({
        code: 'THIRD_PARTY_LEGACY_V1_BLOCKED',
        severity: 'BLOCK',
        tabName: tab.tabName,
        message: 'Legacy horizontal third-party spreadsheet format is permanently blocked. Migrate to ThirdPartyCompactV2.'
      });
      continue;
    }

    const guard = EQ2_verifyAllHeadersResolved(contractKey, tab.headers);
    if (!guard.isClean) {
      ctx.findings.push({ code: 'EQ5_UNRESOLVED_COLUMNS', severity: 'BLOCK', tabName: tab.tabName, message: guard.reason });
    }

    try {
      const adapter = EQ4_getAdapter(contractKey);
      if (typeof adapter !== 'function' || adapter === EQ4_adaptThirdPartyLegacyV1Blocked) {
        ctx.findings.push({
          code: 'EQ5_ADAPTER_BLOCKED',
          severity: 'BLOCK',
          tabName: tab.tabName,
          message: `Adapter for '${contractKey}' is blocked or unavailable.`
        });
      }
    } catch (err) {
      ctx.findings.push({
        code: 'EQ5_ADAPTER_MISSING',
        severity: 'BLOCK',
        tabName: tab.tabName,
        message: String(err && err.message ? err.message : err)
      });
    }
  }
}
