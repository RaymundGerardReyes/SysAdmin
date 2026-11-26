function EQ2_verifyAllHeadersResolved(contractKey, observedHeaders) {
  const def = EQ1_getContractDefinition(contractKey);
  if (!def) {
    return { isClean: false, unresolvedHeaders: observedHeaders || [], reason: `Unknown contract '${contractKey}'.` };
  }
  const allowed = new Set(def.headers.map((h) => h.trim().toLowerCase()));
  const unresolved = (observedHeaders || []).filter((h) => !allowed.has(String(h || '').trim().toLowerCase()));
  return {
    isClean: unresolved.length === 0,
    unresolvedHeaders: unresolved,
    reason: unresolved.length === 0 ? 'All columns resolved.' : `Unresolved or ambiguous columns: ${unresolved.join(', ')}`
  };
}
