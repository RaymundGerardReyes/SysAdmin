function EQ5_decideSafetyVerdict(findings) {
  const list = findings || [];
  const blockCount = list.filter((f) => f.severity === 'BLOCK').length;
  const warnCount = list.filter((f) => f.severity === 'WARN').length;
  const verdict = blockCount > 0 ? 'BLOCK' : (warnCount > 0 ? 'WARN' : 'ALLOW');
  return {
    verdict,
    isSafeToProceed: verdict !== 'BLOCK',
    blockCount,
    warnCount,
    findings: list
  };
}
