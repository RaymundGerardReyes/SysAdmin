function EQ4_adaptEmployeesV1(rows) {
  return (rows || []).map((r, idx) => ({
    sourceRowNumber: idx + 2,
    employeeBusinessId: String(r[0] || '').trim().toUpperCase(),
    firstName: String(r[1] || '').trim(),
    middleName: String(r[2] || '').trim() || null,
    lastName: String(r[3] || '').trim(),
    suffix: String(r[4] || '').trim() || null,
    workEmail: String(r[5] || '').trim().toLowerCase(),
    departmentBusinessId: String(r[6] || '').trim().toUpperCase(),
    jobTitle: String(r[7] || '').trim(),
    startDate: String(r[8] || '').trim(),
    endDate: String(r[9] || '').trim() || null,
    status: String(r[10] || 'Active').trim()
  }));
}
