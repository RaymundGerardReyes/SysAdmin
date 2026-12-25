function EQ0_inventoryWorkbook(spreadsheetId) {
  const ss = spreadsheetId ? SpreadsheetApp.openById(spreadsheetId) : SpreadsheetApp.getActiveSpreadsheet();
  const sheets = ss.getSheets();
  const tabs = sheets.map((sheet) => {
    const lastRow = sheet.getLastRow();
    const lastCol = sheet.getLastColumn();
    const headers = lastRow > 0 && lastCol > 0
      ? sheet.getRange(1, 1, 1, lastCol).getDisplayValues()[0]
      : [];
    const fingerprint = EQ0_computeHeaderFingerprint(headers);
    const formulaStats = EQ0_inspectFormulasAndValidations(sheet, lastRow, lastCol);
    return {
      tabName: sheet.getName(),
      sheetId: sheet.getSheetId(),
      isHidden: sheet.isSheetHidden(),
      totalRows: lastRow,
      nonEmptyDataRows: Math.max(0, lastRow - 1),
      columnCount: lastCol,
      headers,
      headerFingerprint: fingerprint,
      formulaStats
    };
  });

  return {
    workbookId: ss.getId(),
    workbookName: ss.getName(),
    inspectedAtUtc: new Date().toISOString(),
    tabCount: tabs.length,
    tabs
  };
}
