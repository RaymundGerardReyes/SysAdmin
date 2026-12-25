/**
 * EQ8_03_StagingLoader.gs
 * Chunked idempotent staging loader producing validated rows, quarantined exceptions,
 * and ProvenanceInputDto-compatible sample records.
 */
function EQ8_stageSnapshotChunks(snapshot, validatorFn, chunkSize, targetEntityType) {
  var size = chunkSize || 50;
  var entityType = targetEntityType || snapshot.tabName;
  var stagedValid = [];
  var quarantined = [];
  var provenanceSample = [];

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
        if (provenanceSample.length < 25) {
          var businessId =
            entry.data.EmployeeBusinessId ||
            entry.data.DepartmentBusinessId ||
            entry.data.ServiceBusinessId ||
            entry.data.SubscriptionBusinessId ||
            entry.data.UserBusinessId ||
            entry.data.id ||
            ('ROW-' + entry.sourceRowNumber);
          provenanceSample.push({
            sourceSheetName: entry.sourceSheetName,
            sourceRowNumber: entry.sourceRowNumber,
            sourceRowHash: entry.sourceRowHash,
            targetEntityType: entityType,
            targetBusinessId: String(businessId)
          });
        }
      }
    });
  }

  return Object.freeze({
    stagedValidCount: stagedValid.length,
    quarantinedExceptionCount: quarantined.length,
    stagedValid: stagedValid,
    quarantined: quarantined,
    provenanceSample: provenanceSample
  });
}
