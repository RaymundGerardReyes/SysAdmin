function EQ6_findDuplicatePersons(employees) {
  const byBlockingKey = new Map();
  const exceptions = [];
  for (const emp of (employees || [])) {
    const key = `${String(emp.lastName || '').toLowerCase().replace(/[^a-z0-9]/g, '')}|${String(emp.firstName || '').toLowerCase().replace(/[^a-z0-9]/g, '')}`;
    if (!key || key === '|') continue;
    if (byBlockingKey.has(key)) {
      exceptions.push({
        ruleCode: EQ6_QUALITY_RULES.DUPLICATE_PERSON_NAME.code,
        severity: 'Warning',
        sourceSheetName: 'Employees',
        sourceRowNumber: emp.sourceRowNumber,
        sourceBusinessKey: emp.employeeBusinessId,
        fieldName: 'FirstName,LastName',
        description: `Potential duplicate person matching '${byBlockingKey.get(key)}' on normalized name key '${key}'.`,
        isBlocking: false
      });
    } else {
      byBlockingKey.set(key, emp.employeeBusinessId);
    }
  }
  return exceptions;
}
