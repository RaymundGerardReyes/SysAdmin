function EQ0_computeHeaderFingerprint(headers) {
  const canonical = (headers || [])
    .map((h) => String(h || '').trim().toLowerCase())
    .join('|');
  const digest = Utilities.computeDigest(
    Utilities.DigestAlgorithm.SHA_256,
    canonical,
    Utilities.Charset.UTF_8
  );
  return digest
    .map((b) => ((b < 0 ? b + 256 : b).toString(16).padStart(2, '0')))
    .join('')
    .slice(0, 32);
}
