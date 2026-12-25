function EQ6_validateForeignReferences(dataset) {
  const exceptions = [];
  const deptIds = new Set((dataset.departments || []).map((d) => d.departmentBusinessId));
  const empIds = new Set((dataset.employees || []).map((e) => e.employeeBusinessId));
  const svcIds = new Set((dataset.thirdPartyAccess || []).map((a) => a.serviceBusinessId));

  for (const emp of (dataset.employees || [])) {
    if (!deptIds.has(emp.departmentBusinessId)) {
      exceptions.push({
        ruleCode: EQ6_QUALITY_RULES.ORPHAN_REFERENCE.code,
        severity: 'Blocking',
        sourceSheetName: 'Employees',
        sourceRowNumber: emp.sourceRowNumber,
        sourceBusinessKey: emp.employeeBusinessId,
        fieldName: 'DepartmentBusinessId',
        description: `Referenced department '${emp.departmentBusinessId}' does not exist.`,
        isBlocking: true
      });
    }
  }

  for (const acc of (dataset.thirdPartyAccess || [])) {
    if (!empIds.has(acc.employeeBusinessId)) {
      exceptions.push({
        ruleCode: EQ6_QUALITY_RULES.ORPHAN_REFERENCE.code,
        severity: 'Blocking',
        sourceSheetName: 'ThirdPartyServices',
        sourceRowNumber: acc.sourceRowNumber,
        sourceBusinessKey: acc.serviceBusinessId,
        fieldName: 'EmployeeBusinessId',
        description: `Referenced employee '${acc.employeeBusinessId}' does not exist.`,
        isBlocking: true
      });
    }
  }

  for (const sub of (dataset.subscriptions || [])) {
    if (svcIds.size > 0 && !svcIds.has(sub.serviceBusinessId)) {
      exceptions.push({
        ruleCode: EQ6_QUALITY_RULES.ORPHAN_REFERENCE.code,
        severity: 'Blocking',
        sourceSheetName: 'BillingMonitor',
        sourceRowNumber: sub.sourceRowNumber,
        sourceBusinessKey: sub.subscriptionBusinessId,
        fieldName: 'ServiceBusinessId',
        description: `Subscription '${sub.subscriptionBusinessId}' references unknown service '${sub.serviceBusinessId}'.`,
        isBlocking: true
      });
    }
  }

  return exceptions;
}
