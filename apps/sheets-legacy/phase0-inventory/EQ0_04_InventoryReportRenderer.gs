function EQ0_renderInventoryReport(inventoryResult) {
  const payload = JSON.stringify(inventoryResult, null, 2);
  Logger.log('[EQ0 INVENTORY] Workbook=%s Tabs=%s', inventoryResult.workbookName, inventoryResult.tabCount);
  return payload;
}
