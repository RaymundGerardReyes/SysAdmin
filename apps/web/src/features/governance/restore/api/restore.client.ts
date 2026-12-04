import { browserApiFetch } from '@/lib/api/browser-client';
import type { ApiSchema } from '@/types/openapi.generated';

export type RecordVersionSummaryDto = ApiSchema<'RecordVersionSummaryDto'>;
export type RecordVersionDiffDto = ApiSchema<'RecordVersionDiffDto'>;
export type SafeRestoreRequest = ApiSchema<'SafeRestoreRequest'>;
export type SafeRestoreResultDto = ApiSchema<'SafeRestoreResultDto'>;

export function listRecordVersions(entityType: string, entityId: string, limit = 25) {
  const qs = new URLSearchParams({
    entityType,
    entityId,
    limit: String(limit)
  });
  return browserApiFetch<ReadonlyArray<RecordVersionSummaryDto>>(
    `/api/v1/governance/safe-restore/versions?${qs.toString()}`
  );
}

export function compareRecordVersionDiff(versionId: string) {
  return browserApiFetch<RecordVersionDiffDto>(
    `/api/v1/governance/safe-restore/versions/${encodeURIComponent(versionId)}/diff`
  );
}

export function executeSafeFieldRestore(payload: SafeRestoreRequest) {
  return browserApiFetch<SafeRestoreResultDto>('/api/v1/governance/safe-restore/restore', {
    method: 'POST',
    body: payload,
    idempotencyPrefix: 'safe-restore'
  });
}
