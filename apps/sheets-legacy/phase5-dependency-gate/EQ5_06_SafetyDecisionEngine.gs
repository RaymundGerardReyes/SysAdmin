function EQ5_decideSafetyVerdict(findings) {
  if (!Array.isArray(findings)) {
    return Object.freeze({
      verdict: 'BLOCK',
      isSafeToProceed: false,
      blockCount: 1,
      warnCount: 0,
      findings: [{ code: 'EQ5_FINDINGS_INVALID', severity: 'BLOCK', message: 'Safety gate findings list was not provided.' }]
    });
  }

  const blockCount = findings.filter((f) => f && (f.severity === 'BLOCK' || f.isBlocking === true)).length;
  const warnCount = findings.filter((f) => f && f.severity === 'WARN').length;
  const verdict = blockCount > 0 ? 'BLOCK' : (warnCount > 0 ? 'WARN' : 'ALLOW');

  return Object.freeze({
    verdict,
    isSafeToProceed: verdict !== 'BLOCK',
    blockCount,
    warnCount,
    findings
  });
}
