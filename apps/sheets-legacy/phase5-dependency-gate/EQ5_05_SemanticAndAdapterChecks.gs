function EQ5_runSemanticAndAdapterChecks(ctx) {
  for (const tab of ctx.tabs) {
    const contractKey = EQ1_resolveContractKeyForTab(tab.tabName);
    if (!contractKey || contractKey === 'ThirdPartyLegacyV1') continue;
    const guard = EQ2_verifyAllHeadersResolved(contractKey, tab.headers);
    if (!guard.isClean) {
      ctx.findings.push({ code: 'EQ5_UNRESOLVED_COLUMNS', severity: 'BLOCK', tabName: tab.tabName, message: guard.reason });
    }
  }
}
