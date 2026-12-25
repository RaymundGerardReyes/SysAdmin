function EQ6_analyzeStatusAndAtomicity(dataset) {
  const allowedEmpStatus = new Set(['Probationary', 'Active', 'OnLeave', 'Resigned', 'Terminated', 'Inactive']);
  const exceptions = [];
  for (const emp of (dataset.employees || [])) {
    if (!allowedEmpStatus.has(emp.status)) {
      exceptions.push({
        ruleCode: EQ6_QUALITY_RULES.INVALID_STATUS_OR_ATOMICITY.code,
        severity: 'Blocking',
        sourceSheetName: 'Employees',
        sourceRowNumber: emp.sourceRowNumber,
        sourceBusinessKey: emp.employeeBusinessId,
        fieldName: 'Status',
        description: `Unsupported employment status '${emp.status}'.`,
        isBlocking: true
      });
    }
    if (emp.workEmail.indexOf(',') >= 0 || emp.workEmail.indexOf(';') >= 0) {
      exceptions.push({
        ruleCode: EQ6_QUALITY_RULES.INVALID_STATUS_OR_ATOMICITY.code,
        severity: 'Blocking',
        sourceSheetName: 'Employees',
        sourceRowNumber: emp.sourceRowNumber,
        sourceBusinessKey: emp.employeeBusinessId,
        fieldName: 'WorkEmail',
        description: 'Multi-valued email cell violates 1NF atomicity.',
        isBlocking: true
      });
    }
  }
  return exceptions;
}
