/**
 * EQ8_02_SourceSnapshot.gs
 * Captures immutable row-level source snapshot and skips empty trailing rows cleanly.
 */
function EQ8_captureSourceSnapshot(tabName, rawRows) {
  var rows = Array.isArray(rawRows) ? rawRows : [];
  var nonEmpty = [];
  var skippedEmptyCount = 0;

  rows.forEach(function (row, idx) {
    var hasValue = Object.keys(row || {}).some(function (k) {
      return row[k] !== null && row[k] !== undefined && String(row[k]).trim() !== '';
    });
    if (!hasValue) {
      skippedEmptyCount += 1;
    } else {
      nonEmpty.push({
        sourceSheetName: tabName,
        sourceRowNumber: idx + 2,
        data: row,
        sourceRowHash: 'row-' + (idx + 2) + '-' + JSON.stringify(row).length
      });
    }
  });

  return Object.freeze({
    tabName: tabName,
    sourceRowCount: rows.length,
    nonEmptyRows: nonEmpty,
    skippedEmptyCount: skippedEmptyCount
  });
}
