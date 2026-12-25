function EQ5_runHeaderAndStructureChecks(ctx) {
  for (const tab of ctx.tabs) {
    const contractKey = EQ1_resolveContractKeyForTab(tab.tabName);
    if (!contractKey) continue;
    const check = EQ1_detectSheetContract(tab.tabName, tab.headers);
    if (!check.isValid) {
      ctx.findings.push({ code: `EQ5_${check.status}`, severity: 'BLOCK', tabName: tab.tabName, message: check.message });
    }
  }
}
