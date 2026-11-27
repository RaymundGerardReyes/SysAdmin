function EQ6_buildExceptionRegister(spreadsheetId) {
  const dataset = EQ4_assembleCanonicalDataset(spreadsheetId);
  const findings = [
    ...EQ6_findDuplicateBusinessIds('Departments', dataset.departments, 'departmentBusinessId'),
    ...EQ6_findDuplicateBusinessIds('Employees', dataset.employees, 'employeeBusinessId'),
    ...EQ6_findDuplicateBusinessIds('LoginRegistry', dataset.applicationUsers, 'userBusinessId'),
    ...EQ6_findDuplicateBusinessIds('BillingMonitor', dataset.subscriptions, 'subscriptionBusinessId'),
    ...EQ6_findDuplicatePersons(dataset.employees),
    ...EQ6_validateForeignReferences(dataset),
    ...EQ6_analyzeStatusAndAtomicity(dataset),
    ...EQ6_validateDatesAndFinancials(dataset)
  ];

  const blockingCount = findings.filter((f) => f.isBlocking).length;
  return {
    generatedAtUtc: new Date().toISOString(),
    totalFindings: findings.length,
    blockingCount,
    warningCount: findings.length - blockingCount,
    gateVerdict: blockingCount > 0 ? 'BLOCK' : (findings.length > 0 ? 'WARN' : 'ALLOW'),
    findings
  };
}

/**
 * Formats an EQ6 exception register into the exact backend QualityProfilerRequest DTO
 * accepted by POST /api/v1/migration/quality-exceptions/profile.
 */
function EQ6_toApiQualityProfilerRequest(register, migrationRunId) {
  const list = (register && Array.isArray(register.findings)) ? register.findings : [];
  return Object.freeze({
    migrationRunId: migrationRunId || null,
    findings: list.map((f) => ({
      ruleCode: String(f.ruleCode || f.code || 'DQ_UNKNOWN'),
      severity: String(f.severity || (f.isBlocking ? 'Error' : 'Warning')),
      sourceSheetName: String(f.sourceSheetName || f.tabName || 'Unknown'),
      sourceRowNumber: Number(f.sourceRowNumber || 0),
      sourceBusinessKey: f.sourceBusinessKey != null ? String(f.sourceBusinessKey) : null,
      fieldName: String(f.fieldName || 'Row'),
      description: String(f.description || f.message || 'Data quality violation.'),
      isBlocking: Boolean(f.isBlocking)
    }))
  });
}
