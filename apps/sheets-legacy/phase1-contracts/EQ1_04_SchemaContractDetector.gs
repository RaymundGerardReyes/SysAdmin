function EQ1_detectSheetContract(tabName, observedHeaders) {
  const contractKey = EQ1_resolveContractKeyForTab(tabName);
  if (!contractKey) {
    return { tabName, contractKey: null, status: 'UNBOUND_TAB', isValid: false, message: 'Tab is not bound in EQ1_SHEET_BINDINGS.' };
  }

  const def = EQ1_getContractDefinition(contractKey);
  if (!def || def.isBlockedLegacy) {
    return {
      tabName,
      contractKey,
      status: 'LEGACY_BLOCKED',
      isValid: false,
      message: `Contract '${contractKey}' is deprecated and hard-blocked.`
    };
  }

  const expectedFp = EQ0_computeHeaderFingerprint(def.headers);
  const observedFp = EQ0_computeHeaderFingerprint(observedHeaders || []);
  const matches = expectedFp === observedFp;

  return {
    tabName,
    contractKey,
    expectedFingerprint: expectedFp,
    observedFingerprint: observedFp,
    status: matches ? 'VALID' : 'DRIFT_DETECTED',
    isValid: matches,
    message: matches
      ? `Verified contract '${contractKey}' (${observedFp}).`
      : `Header drift on '${tabName}': expected ${expectedFp}, observed ${observedFp}.`
  };
}
