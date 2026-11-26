function EQ6_findDuplicateBusinessIds(sheetName, rows, idProp) {
  const seen = new Map();
  const exceptions = [];
  for (const row of (rows || [])) {
    const key = String(row[idProp] || '').trim().toUpperCase();
    if (!key) continue;
    if (seen.has(key)) {
      exceptions.push({
        ruleCode: EQ6_QUALITY_RULES.DUPLICATE_BUSINESS_ID.code,
        severity: 'Blocking',
        sourceSheetName: sheetName,
        sourceRowNumber: row.sourceRowNumber,
        sourceBusinessKey: key,
        fieldName: idProp,
        description: `Duplicate business ID '${key}' (first seen on row ${seen.get(key)}).`,
        isBlocking: true
      });
    } else {
      seen.set(key, row.sourceRowNumber);
    }
  }
  return exceptions;
}
