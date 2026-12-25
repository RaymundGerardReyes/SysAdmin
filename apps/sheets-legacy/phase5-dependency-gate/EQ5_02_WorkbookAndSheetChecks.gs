function EQ5_runWorkbookAndSheetChecks(ctx) {
  const requiredTabs = ['Departments', 'Employees', 'LoginRegistry', 'ThirdPartyServices', 'BillingMonitor'];
  for (const tab of requiredTabs) {
    if (!ctx.tabsByName[tab]) {
      ctx.findings.push({ code: 'EQ5_MISSING_TAB', severity: 'BLOCK', tabName: tab, message: `Required tab '${tab}' is missing.` });
    }
  }
  if (ctx.tabsByName.LegacyThirdPartyV1) {
    ctx.findings.push({ code: 'EQ5_LEGACY_TAB_PRESENT', severity: 'BLOCK', tabName: 'LegacyThirdPartyV1', message: 'Deprecated LegacyThirdPartyV1 tab detected.' });
  }
}
