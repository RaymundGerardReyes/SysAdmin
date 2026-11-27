/**
 * EQ8_03_StagingLoader.gs
 * Chunked idempotent staging loader separating valid rows from quarantined exceptions.
 */
function EQ8_stageSnapshotChunks(snapshot, validatorFn, chunkSize) {
  var size = chunkSize || 50;
  var stagedValid = [];
  var quarantined = [];

  for (var i = 0; i < snapshot.nonEmptyRows.length; i += size) {
    var chunk = snapshot.nonEmptyRows.slice(i, i + size);
    chunk.forEach(function (entry) {
      var err = validatorFn(entry.data);
      if (err) {
        quarantined.push({
          sourceSheetName: entry.sourceSheetName,
          sourceRowNumber: entry.sourceRowNumber,
          description: err,
          isBlocking: true
        });
      } else {
        stagedValid.push(entry);
      }
    });
  }

  return Object.freeze({
    stagedValidCount: stagedValid.length,
    quarantinedExceptionCount: quarantined.length,
    stagedValid: stagedValid,
    quarantined: quarantined
  });
}
