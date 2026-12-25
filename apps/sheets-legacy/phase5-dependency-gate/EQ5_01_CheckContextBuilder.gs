function EQ5_buildCheckContext(spreadsheetId) {
  const inventory = EQ0_inventoryWorkbook(spreadsheetId);
  return {
    workbookId: inventory.workbookId,
    workbookName: inventory.workbookName,
    inspectedAtUtc: inventory.inspectedAtUtc,
    tabsByName: inventory.tabs.reduce((acc, t) => { acc[t.tabName] = t; return acc; }, {}),
    tabs: inventory.tabs,
    findings: []
  };
}
