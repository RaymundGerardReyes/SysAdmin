function EQ4_readTabReadOnly(spreadsheetId, tabName) {
  const ss = spreadsheetId ? SpreadsheetApp.openById(spreadsheetId) : SpreadsheetApp.getActiveSpreadsheet();
  const sheet = ss.getSheetByName(tabName);
  if (!sheet) {
    return { exists: false, tabName, headers: [], rows: [] };
  }
  const lastRow = sheet.getLastRow();
  const lastCol = sheet.getLastColumn();
  if (lastRow === 0 || lastCol === 0) {
    return { exists: true, tabName, headers: [], rows: [] };
  }
  const values = sheet.getRange(1, 1, lastRow, lastCol).getDisplayValues();
  return {
    exists: true,
    tabName,
    headers: values[0],
    rows: values.slice(1)
  };
}
