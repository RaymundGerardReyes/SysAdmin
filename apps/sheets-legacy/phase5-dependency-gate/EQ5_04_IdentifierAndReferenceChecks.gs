function EQ5_runIdentifierAndReferenceChecks(ctx, canonicalDataset) {
  if (!canonicalDataset) return;
  const deptIds = new Set((canonicalDataset.departments || []).map((d) => d.departmentBusinessId));
  for (const emp of (canonicalDataset.employees || [])) {
    if (!deptIds.has(emp.departmentBusinessId)) {
      ctx.findings.push({
        code: 'EQ5_ORPHAN_DEPT_REF',
        severity: 'BLOCK',
        tabName: 'Employees',
        message: `Row ${emp.sourceRowNumber}: Employee '${emp.employeeBusinessId}' references missing department '${emp.departmentBusinessId}'.`
      });
    }
  }
}
