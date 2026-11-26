function EQ6_validateDatesAndFinancials(dataset) {
  const isoDate = /^\d{4}-\d{2}-\d{2}$/;
  const exceptions = [];

  for (const emp of (dataset.employees || [])) {
    if (!isoDate.test(emp.startDate) || (emp.endDate && !isoDate.test(emp.endDate))) {
      exceptions.push({
        ruleCode: EQ6_QUALITY_RULES.INVALID_DATE_OR_MONEY.code,
        severity: 'Blocking',
        sourceSheetName: 'Employees',
        sourceRowNumber: emp.sourceRowNumber,
        sourceBusinessKey: emp.employeeBusinessId,
        fieldName: 'StartDate/EndDate',
        description: 'Employee dates must be formatted as ISO YYYY-MM-DD.',
        isBlocking: true
      });
    } else if (emp.endDate && emp.endDate < emp.startDate) {
      exceptions.push({
        ruleCode: EQ6_QUALITY_RULES.INVALID_DATE_OR_MONEY.code,
        severity: 'Blocking',
        sourceSheetName: 'Employees',
        sourceRowNumber: emp.sourceRowNumber,
        sourceBusinessKey: emp.employeeBusinessId,
        fieldName: 'EndDate',
        description: `EndDate (${emp.endDate}) precedes StartDate (${emp.startDate}).`,
        isBlocking: true
      });
    }
  }

  for (const sub of (dataset.subscriptions || [])) {
    const amt = Number(sub.expectedAmount);
    if (!Number.isFinite(amt) || amt < 0) {
      exceptions.push({
        ruleCode: EQ6_QUALITY_RULES.INVALID_DATE_OR_MONEY.code,
        severity: 'Blocking',
        sourceSheetName: 'BillingMonitor',
        sourceRowNumber: sub.sourceRowNumber,
        sourceBusinessKey: sub.subscriptionBusinessId,
        fieldName: 'ExpectedAmount',
        description: `Invalid subscription amount '${sub.expectedAmount}'.`,
        isBlocking: true
      });
    }
  }

  return exceptions;
}
