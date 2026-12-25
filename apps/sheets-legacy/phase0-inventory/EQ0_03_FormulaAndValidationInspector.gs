function EQ0_inspectFormulasAndValidations(sheet, lastRow, lastCol) {
  if (lastRow <= 1 || lastCol <= 0) {
    return { sampleRowsInspected: 0, formulaCellCount: 0, validationRuleCount: 0 };
  }
  const sampleRows = Math.min(lastRow - 1, 50);
  const range = sheet.getRange(2, 1, sampleRows, lastCol);
  const formulas = range.getFormulas();
  const validations = range.getDataValidations();
  let formulaCellCount = 0;
  let validationRuleCount = 0;

  for (let r = 0; r < sampleRows; r++) {
    for (let c = 0; c < lastCol; c++) {
      if (formulas[r][c]) formulaCellCount++;
      if (validations[r][c] != null) validationRuleCount++;
    }
  }

  return { sampleRowsInspected: sampleRows, formulaCellCount, validationRuleCount };
}
