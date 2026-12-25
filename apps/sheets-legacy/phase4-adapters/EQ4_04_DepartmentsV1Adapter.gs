function EQ4_adaptDepartmentsV1(rows) {
  return (rows || []).map((r, idx) => ({
    sourceRowNumber: idx + 2,
    departmentBusinessId: String(r[0] || '').trim().toUpperCase(),
    name: String(r[1] || '').trim(),
    description: String(r[2] || '').trim() || null,
    parentDepartmentBusinessId: String(r[3] || '').trim().toUpperCase() || null,
    status: String(r[4] || 'Active').trim()
  }));
}
