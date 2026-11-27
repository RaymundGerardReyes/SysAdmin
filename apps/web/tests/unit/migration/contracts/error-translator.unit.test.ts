import { describe, expect, it } from 'vitest';
import { translateProblemDetails } from '@/lib/api/error-translator';

describe('translateProblemDetails', () => {
  it('translates ThirdPartyLegacyV1 block and concurrency conflict into actionable guidance', () => {
    const legacyErr = translateProblemDetails(
      {
        status: 422,
        errorCode: 'THIRD_PARTY_LEGACY_V1_BLOCKED',
        detail: 'Legacy horizontal sheet rejected.',
        correlationId: 'corr-legacy-01'
      },
      422
    );

    expect(legacyErr.actionableGuidance).toMatch(/ThirdPartyCompactV2/);
    expect(legacyErr.correlationId).toBe('corr-legacy-01');
    expect(legacyErr.isConcurrencyConflict).toBe(false);

    const concurrencyErr = translateProblemDetails(
      {
        status: 409,
        errorCode: 'OPTIMISTIC_CONCURRENCY_CONFLICT',
        detail: 'RowVersion mismatch.'
      },
      409
    );

    expect(concurrencyErr.isConcurrencyConflict).toBe(true);
    expect(concurrencyErr.actionableGuidance).toMatch(/Reload the latest version/i);
  });
});
