function EQ4_adaptThirdPartyCompactV2(rows) {
  return (rows || []).map((r, idx) => ({
    sourceRowNumber: idx + 2,
    serviceBusinessId: String(r[0] || '').trim().toUpperCase(),
    serviceName: String(r[1] || '').trim(),
    category: String(r[2] || '').trim(),
    accountIdentifier: String(r[3] || '').trim().toLowerCase(),
    isSharedAccount: String(r[4] || '').trim().toLowerCase() === 'true',
    employeeBusinessId: String(r[5] || '').trim().toUpperCase(),
    accessRole: String(r[6] || '').trim()
  }));
}
