function EQ6_profileFieldCompleteness(rows, requiredFields) {
  const stats = {};
  for (const field of requiredFields) {
    let missing = 0;
    for (const r of (rows || [])) {
      if (r[field] === null || r[field] === undefined || String(r[field]).trim() === '') missing++;
    }
    stats[field] = { totalRows: (rows || []).length, missingCount: missing };
  }
  return stats;
}
