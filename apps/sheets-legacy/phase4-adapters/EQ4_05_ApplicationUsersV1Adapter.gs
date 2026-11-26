function EQ4_adaptApplicationUsersV1(rows) {
  return (rows || []).map((r, idx) => {
    const desiredRaw = String(r[4] || '').trim().toLowerCase();
    return {
      sourceRowNumber: idx + 2,
      userBusinessId: String(r[0] || '').trim().toUpperCase(),
      email: String(r[1] || '').trim().toLowerCase(),
      displayName: String(r[2] || '').trim(),
      linkedEmployeeBusinessId: String(r[3] || '').trim().toUpperCase() || null,
      desiredEnabled: desiredRaw === 'true' || desiredRaw === 'enabled' || desiredRaw === '1'
    };
  });
}
