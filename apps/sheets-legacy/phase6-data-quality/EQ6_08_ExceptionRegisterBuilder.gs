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
