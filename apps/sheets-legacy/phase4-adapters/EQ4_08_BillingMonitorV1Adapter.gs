function EQ4_adaptBillingMonitorV1(rows) {
  return (rows || []).map((r, idx) => ({
    sourceRowNumber: idx + 2,
    subscriptionBusinessId: String(r[0] || '').trim().toUpperCase(),
    serviceBusinessId: String(r[1] || '').trim().toUpperCase(),
    planName: String(r[2] || '').trim(),
    cycle: String(r[3] || 'Monthly').trim(),
    expectedAmount: String(r[4] || '0').trim(),
    currencyCode: String(r[5] || 'PHP').trim().toUpperCase(),
    verifiedNextDueDate: String(r[6] || '').trim() || null
  }));
}
