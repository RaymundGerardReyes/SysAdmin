/**
 * EQ8_02_SourceSnapshot.gs
 * Captures immutable row-level source snapshot with deterministic row hashes and skips empty rows.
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
      var rowNumber = idx + 2;
      var canonical = JSON.stringify(row);
      var hashHex = typeof EQ8_fnv1aHex === 'function' ? EQ8_fnv1aHex(canonical) : String(canonical.length);
      nonEmpty.push({
        sourceSheetName: tabName,
        sourceRowNumber: rowNumber,
        data: row,
        sourceRowHash: 'row-' + rowNumber + '-' + hashHex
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
